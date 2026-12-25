# Photographs the screens of the built game, on a test save. Pictures go to Builds/DEEPFALL-<version>/UiShots.
#   pages = inventory pages (quick)   play = the display in play (quick)
#   tabs = character, quests, settings and pause, also with the largest words on plain backs (quick)
#   clicks = works the tabs, settings and pause menu with a pretend mouse, and lists what went wrong
#   menus = the menus of the hub's places: signs, benches, portals, the Gambler, rack, decorations, ring and stories
#   hubclicks = works those menus with the pretend mouse
#   boards = quest board, trainer, records, mirror, co-op board, a run's end and the altar's choice
#   boardclicks = works those with the pretend mouse and keyboard
#   main = the main menu, the save slots and the loading screen
#   mainopening = the start-up scene as it plays, and the menu it opens on
#   mainclicks = works those, and goes below and home again
#   views = the pictures the loading screen and the save slots show, for choosing from (UiShots/Views); -Place picks the floor's
#   hub = every hub menu, pause, settings and save slots, then the first dungeon screens
# Two can run at once if each has a -Save of its own.
param([string]$Part = 'pages', [int]$Width = 1920, [int]$Height = 1080, [string]$Build, [string]$Save = 'testshots', [string]$Place = 'Dungeon')
. "$PSScriptRoot/common.ps1"
if (-not $Build) { $Build = $Version }
$exe = (Get-ChildItem (Join-Path $Root "Builds/DEEPFALL-$Build") -Recurse -Filter DEEPFALL.exe | Select-Object -First 1).FullName
$log = Join-Path $Logs $(if ($Save -eq 'testshots') { 'screens.log' } else { "screens_$Save.log" })
$more = @(if ($Part -like 'main*') { '-deepfallMenu' }) + @(if ($Part -eq 'mainopening') { '-deepfallOpening' }) + @(if ($Part -eq 'views') { '-deepfallPlace', $Place })
$began = Get-Date
$p = Start-Process $exe -ArgumentList (@('-deepfallUiShots', '-deepfallSave', $Save, '-deepfallPart', $Part, '-deepfallAltar', '-screen-fullscreen', '0', '-screen-width', $Width, '-screen-height', $Height, '-logFile', "`"$log`"") + $more) -PassThru
if (-not $p.WaitForExit(300000)) { 'Stopped after 5 minutes'; $p.Kill() }
"Errors: $(@(Select-String $log -Pattern 'Exception|Crash!!!').Count)"
Get-ChildItem (Join-Path (Split-Path $exe) 'UiShots') -Filter *.png | Where-Object LastWriteTime -ge $began | ForEach-Object FullName

if ($Part -like '*clicks') { Select-String $log -Pattern 'clicks: (WRONG|\d+ of)' | ForEach-Object Line }
