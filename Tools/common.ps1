# Shared by the other scripts. Change $Unity if the editor moves.
$Unity = 'F:/Unity/6000.7.0f1/Editor/Unity.exe'
$Root = Split-Path $PSScriptRoot -Parent
$Game = Join-Path $Root 'Game'
$Logs = Join-Path $Root 'Builds/Logs'
New-Item -ItemType Directory -Force $Logs | Out-Null
$Version = ((Select-String (Join-Path $Game 'ProjectSettings/ProjectSettings.asset') -CaseSensitive -Pattern '^\s*bundleVersion: (.+)').Matches[0].Groups[1].Value).Trim()

# Runs one of the project's editor methods without opening the editor. The editor must be closed.
function Invoke-Editor([string]$Method, [string]$LogName, [string[]]$More = @()) {
    $log = Join-Path $Logs $LogName
    $p = Start-Process $Unity -ArgumentList (@('-batchmode', '-quit', '-projectPath', "`"$Game`"", '-executeMethod', "Deepfall.EditorTools.$Method", '-logFile', "`"$log`"") + $More) -Wait -PassThru
    Select-String $log -Pattern 'error CS|warning CS|Exception' | ForEach-Object Line | Select-Object -Unique -First 20
    "$Method finished with code $($p.ExitCode) (0 is good). Log: $log"
    if ($p.ExitCode -ne 0) { exit 1 }
}
