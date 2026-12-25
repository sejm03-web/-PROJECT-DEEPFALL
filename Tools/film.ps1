# Films actions in a built game, through your own eyes and as a friend sees them, and makes videos to compare.
#   Tools/film.ps1 -Take before -Of all              every action
#   Tools/film.ps1 -Take after -Of cutlass_*,potion  some of them (names: Runtime/Combat/FilmTrial.cs)
#   -Wear SteelCuirass,PlatedGauntlets films them in armour.
#   -Trying uses the cutlass's blows and the moves in Game/ArtSource as they are now, without a new build.
# Videos go to Builds/Films/<take>. Open Builds/Films/compare.html to see two takes side by side.
param([Parameter(Mandatory = $true)][string]$Take, [string]$Of = 'all', [string]$Build = 'motion', [int]$Rate = 60, [string]$Save = 'filmshots', [switch]$KeepFrames, [switch]$Trying, [string]$Wear, [int]$Who = 0)
. "$PSScriptRoot/common.ps1"
$films = Join-Path $Root 'Builds/Films'
$frames = Join-Path $films "frames_$Take"
$exe = (Get-ChildItem (Join-Path $Root "Builds/DEEPFALL-$Build") -Recurse -Filter DEEPFALL.exe | Select-Object -First 1).FullName
if (Test-Path $frames) { Remove-Item $frames -Recurse -Force -Confirm:$false }
New-Item -ItemType Directory -Force $frames | Out-Null

# Shared between up to four copies of the game, each on a save of its own. Game time is fixed to the frame, so it films the same.
$shares = if ($Of -eq 'all') {
    'fists_*,dagger_*,cutlass_*', 'club_*,hammer_*,throw_*,potion,bandage,whetstone,patches,standing,walking', 'pistol_*,quick_pistol_*,double_pistol_*', 'musket_*,blunderbuss_*'
} else {
    $each = $Of.Split(',')
    0..([Math]::Min(4, $each.Count) - 1) | ForEach-Object { $n = $_; (0..($each.Count - 1) | Where-Object { $_ % 4 -eq $n } | ForEach-Object { $each[$_] }) -join ',' }
}
$copies = @(); $n = 0
foreach ($share in @($shares)) {
    $n++
    $log = Join-Path $Logs "film_$n.log"
    $copies += @{ Log = $log; Run = (Start-Process $exe -ArgumentList '-deepfallUiShots', '-deepfallSave', "$Save$n", '-deepfallPart', 'hands', '-deepfallAltar', '-deepfallFilm', "`"$share`"", '-deepfallFilmTo', "`"$frames`"", '-deepfallFilmRate', $Rate, '-deepfallFilmWho', $Who, $(if ($Wear) { '-deepfallFilmWear' } else { '-deepfallBare' }), "`"$(if ($Wear) { $Wear } else { 'yes' })`"", $(if ($Trying) { '-deepfallFilmFrom' } else { '-deepfallNoTry' }), "`"$(Join-Path $Game 'ArtSource')`"", '-screen-fullscreen', '0', '-screen-width', 1280, '-screen-height', 720, '-logFile', "`"$log`"" -PassThru) }
}
$until = (Get-Date).AddMinutes(9)
foreach ($copy in $copies) {
    if (-not $copy.Run.WaitForExit([Math]::Max(1, ($until - (Get-Date)).TotalMilliseconds))) { 'Stopped a copy after 9 minutes'; $copy.Run.Kill() }
    $wrong = @(Select-String $copy.Log -Pattern 'Exception|Crash!!!|film: no ')
    "Copy: $(@(Select-String $copy.Log -Pattern 'film: .* done').Count) filmed, $($wrong.Count) errors $($wrong | Select-Object -First 2 | ForEach-Object Line)"
}

# The videos, also four at a time.
$makers = 0..3 | ForEach-Object { Start-Process 'F:/Blender/blender.exe' -ArgumentList '-b', '--factory-startup', '-P', "`"$(Join-Path $Game 'ArtSource/film.py')`"", '--', "`"$frames`"", "`"$(Join-Path $films $Take)`"", $Rate, $_, 4 -WindowStyle Hidden -RedirectStandardOutput (Join-Path $Logs "film_video_$_.log") -PassThru }
$makers | ForEach-Object { $_.WaitForExit() }
"Videos: $(@(Get-ChildItem (Join-Path $films $Take) -Filter *.mp4).Count)"
if (-not $KeepFrames) { Remove-Item $frames -Recurse -Force -Confirm:$false }

# The page to compare them on, told which takes and films there are.
$takes = Get-ChildItem $films -Directory | Where-Object Name -notlike 'frames_*' | Sort-Object CreationTime
$list = ($takes | ForEach-Object { "'$($_.Name)': [" + ((Get-ChildItem $_.FullName -Filter *.mp4 | ForEach-Object { "'$($_.BaseName)'" }) -join ', ') + ']' }) -join ', '
(Get-Content (Join-Path $PSScriptRoot 'compare.html') -Raw).Replace('/*TAKES*/', $list).Replace('/*STAMP*/', "$([DateTimeOffset]::Now.ToUnixTimeSeconds())") | Set-Content (Join-Path $films 'compare.html') -Encoding utf8
"Films: $(Join-Path $films 'compare.html')"
