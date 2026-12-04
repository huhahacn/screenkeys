$p = Get-Process -Id 38376 -ErrorAction SilentlyContinue
if (-not $p) { Write-Output "already exited"; exit 0 }
$null = $p.CloseMainWindow()
Start-Sleep -Seconds 2
$p2 = Get-Process -Id 38376 -ErrorAction SilentlyContinue
if ($p2) {
  Write-Output "still running; force stop"
  Stop-Process -Id 38376 -Force
  Start-Sleep -Seconds 1
}
if (Get-Process -Id 38376 -ErrorAction SilentlyContinue) { Write-Output "FAILED to stop" } else { Write-Output "stopped" }
