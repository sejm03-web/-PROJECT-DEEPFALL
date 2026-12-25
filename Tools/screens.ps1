# Photographs the screens of the built game, on a test save. Pictures go to Builds/DEEPFALL-<version>/UiShots.
#   pages = inventory pages (quick)   hub = every hub menu, pause, settings and save slots, then the first dungeon screens
param([string]$Part = 'pages', [int]$Width = 1920, [int]$Height = 1080, [string]$Build)
. "$PSScriptRoot/common.ps1"
if (-not $Build) { $Build = $Version }
$exe = (Get-ChildItem (Join-Path $Root "Builds/DEEPFALL-$Build") -Recurse -Filter DEEPFALL.exe | Select-Object -First 1).FullName
$log = Join-Path $Logs 'screens.log'
$began = Get-Date
$p = Start-Process $exe -ArgumentList '-deepfallUiShots', '-deepfallSave', 'testshots', '-deepfallPart', $Part, '-deepfallAltar', '-screen-fullscreen', '0', '-screen-width', $Width, '-screen-height', $Height, '-logFile', "`"$log`"" -PassThru
if (-not $p.WaitForExit(300000)) { 'Stopped after 5 minutes'; $p.Kill() }
"Errors: $(@(Select-String $log -Pattern 'Exception|Crash!!!').Count)"
Get-ChildItem (Join-Path (Split-Path $exe) 'UiShots') -Filter *.png | Where-Object LastWriteTime -ge $began | ForEach-Object FullName
