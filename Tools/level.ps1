# Rebuilds every scene, prefab and made model from code. Needed after changing anything in Scripts/Editor.
. "$PSScriptRoot/common.ps1"
Invoke-Editor 'PlayerTestLevelBuilder.Build' 'level.log'
