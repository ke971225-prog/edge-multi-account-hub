$ws = New-Object -ComObject WScript.Shell
$desktop = [Environment]::GetFolderPath("Desktop")
$lnkPath = Join-Path $desktop "Edge多账号工作台.lnk"
$exePath = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "EdgeHub.exe"

$lnk = $ws.CreateShortcut($lnkPath)
$lnk.TargetPath = $exePath
$lnk.WorkingDirectory = Split-Path -Parent $exePath
$lnk.IconLocation = "$exePath,0"
$lnk.Save()

Write-Host "已创建桌面快捷方式: $lnkPath"
