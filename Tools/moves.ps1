# Movements keyed in Blender (Game/ArtSource/Moves/*.blend): makes any that are missing, and exports them all.
#   Tools/moves.ps1          export only: Tools/film.ps1 -Trying films them without a build
#   Tools/moves.ps1 -Bake    and puts them, and the blows, into the game (Unity closed)
param([switch]$Bake)
. "$PSScriptRoot/common.ps1"
& 'F:/Blender/blender.exe' -b --factory-startup -P (Join-Path $Game 'ArtSource/moves.py') -- set export | Select-String -Pattern '^MOVES|Error|Traceback'
if ($Bake) { Invoke-Editor 'MoveBaker.Both' 'moves.log' }
