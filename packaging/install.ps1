param(
    [switch]$Uninstall,
    [string]$Source
)

$ErrorActionPreference = "Stop"
$packRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$dest = Join-Path $env:LOCALAPPDATA "SplitRatio"
$name = "Split-screen ratio"
$programs = [Environment]::GetFolderPath("Programs")
$shortcut = Join-Path $programs "$name.lnk"
$oldShortcut = Join-Path $programs "分屏比例.lnk"
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$name"

function Stop-App {
    Get-Process -Name "SplitRatio", "Split-screen-ratio" -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 400
}

function Remove-Registration {
    Remove-Item $shortcut, $oldShortcut -Force -ErrorAction SilentlyContinue
    if (Test-Path $uninstallKey) { Remove-Item $uninstallKey -Force }
}

if ($Uninstall) {
    Stop-App
    Remove-Registration
    Start-Process -FilePath "cmd.exe" -WindowStyle Hidden -ArgumentList "/c", "timeout /t 1 /nobreak >nul & rd /s /q `"$dest`""
    return
}

if (-not $Source) {
    foreach ($candidate in @("Split-screen-ratio.exe", "SplitRatio.exe")) {
        $path = Join-Path $packRoot $candidate
        if (Test-Path $path) { $Source = $path; break }
    }
}
if (-not $Source -or -not (Test-Path $Source)) {
    throw "找不到要安装的程序。把发布目录传给 -Source，或把 exe 放在这个脚本旁边。"
}

Stop-App
if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
New-Item -ItemType Directory -Force -Path $dest | Out-Null

$sourceItem = Get-Item $Source
if ($sourceItem.PSIsContainer) {
    Copy-Item -Path (Join-Path $sourceItem.FullName "*") -Destination $dest -Recurse -Force
} else {
    Copy-Item -Path $sourceItem.FullName -Destination (Join-Path $dest $sourceItem.Name) -Force
}
Copy-Item -Path $PSCommandPath -Destination (Join-Path $dest "install.ps1") -Force
$iconSrc = Join-Path $packRoot "icon.ico"
if (-not (Test-Path $iconSrc)) { $iconSrc = Join-Path $packRoot "..\src\SplitRatio\icon.ico" }
if (Test-Path $iconSrc) {
    Copy-Item -Path $iconSrc -Destination (Join-Path $dest "icon.ico") -Force
}

$exe = Get-ChildItem $dest -Filter "Split-screen-ratio.exe" -File | Select-Object -First 1
if (-not $exe) { $exe = Get-ChildItem $dest -Filter "SplitRatio.exe" -File | Select-Object -First 1 }
if (-not $exe) { throw "安装目录里没有 Split-screen-ratio.exe。" }

$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut($shortcut)
$link.TargetPath = $exe.FullName
$link.WorkingDirectory = $dest
$link.Description = $name
$iconDest = Join-Path $dest "icon.ico"
if (Test-Path $iconDest) { $link.IconLocation = "$iconDest,0" }
$link.Save()
Remove-Item $oldShortcut -Force -ErrorAction SilentlyContinue

$version = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe.FullName).FileVersion
if (-not $version) { $version = "0.1.1" }
$bytes = (Get-ChildItem $dest -Recurse -File | Measure-Object Length -Sum).Sum
$powershell = (Get-Command powershell.exe).Source
$removeCommand = "`"$powershell`" -NoProfile -ExecutionPolicy Bypass -File `"$dest\install.ps1`" -Uninstall"
New-Item -Path $uninstallKey -Force | Out-Null
Set-ItemProperty $uninstallKey DisplayName $name
Set-ItemProperty $uninstallKey DisplayVersion $version
Set-ItemProperty $uninstallKey Publisher "TylerRay782"
Set-ItemProperty $uninstallKey InstallLocation $dest
Set-ItemProperty $uninstallKey DisplayIcon $exe.FullName
Set-ItemProperty $uninstallKey UninstallString $removeCommand
Set-ItemProperty $uninstallKey QuietUninstallString $removeCommand
Set-ItemProperty $uninstallKey NoModify 1 -Type DWord
Set-ItemProperty $uninstallKey NoRepair 1 -Type DWord
Set-ItemProperty $uninstallKey EstimatedSize ([int]($bytes / 1KB)) -Type DWord
Set-ItemProperty $uninstallKey InstallDate (Get-Date -Format "yyyyMMdd")

Start-Process $exe.FullName
Write-Output "installed $name $version"
Write-Output $exe.FullName
