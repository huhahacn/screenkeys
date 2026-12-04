Add-Type -AssemblyName System.Drawing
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

$outPath = $args[0]

# 1) 按住第三个按钮 1.3 秒后松手 -> 气泡浮起并保留
Click 1288 1466 1300
Start-Sleep -Milliseconds 300

# 2) 点气泡里的粘贴按钮
Click 1290 1361 70
Start-Sleep -Milliseconds 500

$bmp = New-Object System.Drawing.Bitmap(860, 200)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen(860, 1350, 0, 0, (New-Object System.Drawing.Size(860, 200)))
$bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()
"done"
