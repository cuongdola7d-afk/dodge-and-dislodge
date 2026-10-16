param([Parameter(Mandatory=$true)][string]$UnityPath)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) { throw 'Pass the path to an existing Unity 6000.6.5f1 installation. This script never installs Unity.' }
$projectPath = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$logDirectory = Join-Path $projectPath 'Logs\M6b'
New-Item -ItemType Directory -Force -Path $logDirectory | Out-Null
$buildLog = Join-Path $logDirectory ("build-$stamp.log")
Write-Output 'Close this project in Unity first. Running import, offline checks and full Windows build; no Cloud tests.'
$unityProcess = Start-Process -FilePath $UnityPath -ArgumentList @(
    '-batchmode', '-quit', '-projectPath', ('"' + $projectPath + '"'),
    '-executeMethod', 'DodgeDislodge.Editor.M6bProjectTools.BuildVerified',
    '-logFile', ('"' + $buildLog + '"')
) -Wait -PassThru -WindowStyle Hidden
if ($unityProcess.ExitCode -ne 0 -or !(Test-Path -LiteralPath $buildLog) -or
    !(Select-String -LiteralPath $buildLog -SimpleMatch '[M6b] Windows build PASS' -Quiet)) {
    throw "M6b build/checks did not pass. Inspect $buildLog. Do not distribute an old player."
}
$playerFolder = Join-Path $projectPath 'Builds\M6bWindows'
if (!(Test-Path -LiteralPath (Join-Path $playerFolder 'M6b-build.txt'))) { throw 'Successful build marker missing.' }
$archive = Join-Path $projectPath ("Builds\M6bWindows-$stamp.zip")
Compress-Archive -Path (Join-Path $playerFolder '*') -DestinationPath $archive
Get-FileHash -Algorithm SHA256 -LiteralPath $archive
Write-Output "Complete player folder archived: $archive"
Write-Output 'Compile/offline checks/build are distinct from render and GUI two-machine acceptance. See docs/m6b-testing.md.'
