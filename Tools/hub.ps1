# Rebuilds only the hub and writes pictures of it to Builds/Poses. Much quicker than level.ps1.
. "$PSScriptRoot/common.ps1"
Invoke-Editor 'PlayerTestLevelBuilder.HubOnly' 'hub.log'
