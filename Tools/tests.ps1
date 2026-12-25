# Runs every automated test. The editor must be closed.
. "$PSScriptRoot/common.ps1"
$results = Join-Path $Logs 'tests.xml'
if (Test-Path $results) { Remove-Item $results }
$p = Start-Process $Unity -ArgumentList '-batchmode', '-projectPath', "`"$Game`"", '-runTests', '-testPlatform', 'EditMode', '-testResults', "`"$results`"", '-logFile', "`"$(Join-Path $Logs 'tests.log')`"" -Wait -PassThru
if (-not (Test-Path $results)) { "No results: it probably didn't compile. See $(Join-Path $Logs 'tests.log')"; exit 1 }
[xml]$x = Get-Content $results
"Passed $($x.'test-run'.passed) of $($x.'test-run'.total)"
$x.SelectNodes("//test-case[@result='Failed']") | ForEach-Object { $_.fullname; $_.failure.message.InnerText }
