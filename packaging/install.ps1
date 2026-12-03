$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$dest = Join-Path $env:LOCALAPPDATA "SplitRatio"
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Copy-Item -Force (Join-Path $here "SplitRatio.exe") (Join-Path $dest "SplitRatio.exe")
$shortcut = Join-Path ([Environment]::GetFolderPath("Programs")) "Split-screen ratio.lnk"
$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut($shortcut)
$link.TargetPath = Join-Path $dest "SplitRatio.exe"
$link.WorkingDirectory = $dest
$link.Save()
Start-Process (Join-Path $dest "SplitRatio.exe")
