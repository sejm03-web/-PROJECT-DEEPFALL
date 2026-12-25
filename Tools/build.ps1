# Makes the Windows game and its zip in Builds/DEEPFALL-<version>. Set the version first.
. "$PSScriptRoot/common.ps1"
Invoke-Editor 'WindowsBuild.Build' 'windows.log'
