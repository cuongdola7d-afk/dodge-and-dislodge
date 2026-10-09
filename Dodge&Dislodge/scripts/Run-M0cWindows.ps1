param(
    [ValidatePattern('^[A-Za-z0-9_-]{1,30}$')]
    [Alias('Profile')]
    [string]$AuthenticationProfile = 'm0a_windows',
    [string]$DisplayName = 'Player B',
    [string]$Environment = 'production',
    [string]$Region = 'asia-southeast1'
)

$projectRoot = Split-Path -Parent $PSScriptRoot
$executable = Join-Path $projectRoot 'Builds/M0cWindows/DodgeDislodge.exe'
if (-not (Test-Path -LiteralPath $executable)) {
    throw 'Build is missing. In Unity, use Dodge & Dislodge > M0c > Build Windows test.'
}
$logDirectory = Join-Path $projectRoot 'Logs'
New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
$playerLog = Join-Path $logDirectory "M0c-Windows-$AuthenticationProfile.log"
Write-Output "Profile: $AuthenticationProfile | Log: $playerLog"
& $executable '-dd-profile' $AuthenticationProfile '-dd-name' $DisplayName '-dd-environment' $Environment '-dd-region' $Region '-screen-fullscreen' '0' '-screen-width' '1280' '-screen-height' '800' '-logFile' $playerLog
