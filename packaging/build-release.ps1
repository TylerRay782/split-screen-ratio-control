$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$publish = Join-Path $root "artifacts\publish"
$stage = Join-Path $root "artifacts\stage"
$setup = Join-Path $root "artifacts\SplitRatio-Setup-windows.exe"
$portable = Join-Path $root "artifacts\SplitRatio-windows.exe"
$tempStage = Join-Path $env:TEMP "splitratio-stage"
$tempSetup = Join-Path $env:TEMP "SplitRatio-Setup-windows.exe"
$sed = Join-Path $env:TEMP "splitratio.sed"

dotnet publish (Join-Path $root "src\SplitRatio\SplitRatio.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $publish

New-Item -ItemType Directory -Force -Path $stage | Out-Null
Copy-Item -Force (Join-Path $publish "Split-screen-ratio.exe") (Join-Path $stage "SplitRatio.exe")
Copy-Item -Force (Join-Path $PSScriptRoot "install.ps1"), (Join-Path $PSScriptRoot "install.cmd") $stage
Copy-Item -Force (Join-Path $root "src\SplitRatio\icon.ico") (Join-Path $stage "icon.ico")

Remove-Item $tempStage -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item $tempSetup, $sed -Force -ErrorAction SilentlyContinue
Copy-Item -Recurse -Force $stage $tempStage

$sedText = @"
[Version]
Class=IEXPRESS
SEDVersion=3
[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=1
HideExtractAnimation=1
UseLongFileName=1
InsideCompressed=0
CAB_FixedSize=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=
DisplayLicense=
FinishMessage=Split-screen ratio is ready.
TargetName=$tempSetup
FriendlyName=Split-screen ratio
AppLaunched=install.cmd
PostInstallCmd=<None>
AdminQuietInstCmd=
UserQuietInstCmd=
SourceFiles=SourceFiles
[SourceFiles]
SourceFiles0=$tempStage
[SourceFiles0]
SplitRatio.exe=
icon.ico=
install.ps1=
install.cmd=
"@

$encoding = New-Object System.Text.UnicodeEncoding($false, $false)
[System.IO.File]::WriteAllText($sed, $sedText.Replace("`n", "`r`n"), $encoding)

$iexpress = Join-Path $env:WINDIR "System32\iexpress.exe"
$p = Start-Process -FilePath $iexpress -ArgumentList "/N", "/Q", $sed -PassThru -Wait
if ($p.ExitCode -ne 0 -or -not (Test-Path $tempSetup)) {
    throw "IExpress failed. Exit code $($p.ExitCode)."
}

Copy-Item -Force $tempSetup $setup
Copy-Item -Force (Join-Path $stage "SplitRatio.exe") $portable
Write-Output "built $setup"
Write-Output "built $portable"