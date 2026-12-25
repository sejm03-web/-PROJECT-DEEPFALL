# Photographs the co-op screens: two copies of the built game on this PC, one hosting and one joining, on test saves.
# Pictures go to Builds/DEEPFALL-<version>/UiShots, named 11..._host and 11..._join. -Largest: with the largest words on plain backs.
param([int]$Width = 1920, [int]$Height = 1080, [string]$Build, [switch]$Largest)
. "$PSScriptRoot/common.ps1"
if (-not $Build) { $Build = $Version }
$exe = (Get-ChildItem (Join-Path $Root "Builds/DEEPFALL-$Build") -Recurse -Filter DEEPFALL.exe | Select-Object -First 1).FullName
$copies = foreach ($who in 'host', 'join') {
    $log = Join-Path $Logs "pair_$who.log"
    $role = if ($who -eq 'host') { '-deepfallCoopHost' } else { '-deepfallCoopJoin' }
    Start-Process $exe -PassThru -ArgumentList (@('-deepfallCoopShots', '-deepfallSave', "pair$who", $role, '-screen-fullscreen', '0', '-screen-width', $Width, '-screen-height', $Height, '-logFile', "`"$log`"") + @(if ($Largest) { '-deepfallLargest' }))
    Start-Sleep 6
}
$copies | ForEach-Object { if (-not $_.WaitForExit(240000)) { 'Stopped after 4 minutes'; $_.Kill() } }
foreach ($who in 'host', 'join') {
    $log = Join-Path $Logs "pair_$who.log"
    "${who}: errors $(@(Select-String $log -Pattern 'Exception|Crash!!!').Count), finished $([bool](Select-String $log -Pattern 'is done' -Quiet))"
    Select-String $log -Pattern 'pictures: WRONG' | ForEach-Object Line
}
