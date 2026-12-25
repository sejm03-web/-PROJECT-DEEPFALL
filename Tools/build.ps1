# Makes the Windows game and its zip in Builds/DEEPFALL-<version>. Set the version first.
#   -Name motion = Builds/DEEPFALL-motion instead, for a build to try things in, without replacing another
param([string]$Name)
. "$PSScriptRoot/common.ps1"
$more = @(if ($Name) { '-deepfallBuildName', $Name })
Invoke-Editor 'WindowsBuild.Build' 'windows.log' $more
