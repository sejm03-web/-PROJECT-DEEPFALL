# Photographs one kind of model, without rebuilding the game. Pictures go to Builds/Poses. The editor must be closed.
#   -Of WeaponSheet.Render   (or any other picture method: see Docs/HANDOVER_3D_MODELS.md)
param([Parameter(Mandatory = $true)][string]$Of)
. "$PSScriptRoot/common.ps1"
$began = Get-Date
Invoke-Editor $Of 'pictures.log'
Get-ChildItem (Join-Path $Root 'Builds/Poses') -Filter *.png | Where-Object LastWriteTime -ge $began | ForEach-Object FullName
