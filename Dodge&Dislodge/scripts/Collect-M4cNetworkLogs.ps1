param(
 [ValidatePattern('^[A-Za-z0-9_-]{1,32}$')][string]$Label='wifi',
 [string]$OutputDirectory=(Join-Path $env:USERPROFILE 'Desktop\M4cNetworkEvidence'),
 [string]$EditorLogPath=(Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log')
)
$ErrorActionPreference='Stop'
$stamp=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')
$target=Join-Path $OutputDirectory ($Label+'-'+$stamp)
New-Item -ItemType Directory -Path $target -Force | Out-Null
function Save-SafeLog([string]$Source,[string]$Name) {
 if(-not (Test-Path -LiteralPath $Source)){ Write-Output ('Missing: '+$Source);return }
 # Unity keeps active logs open for writing; allow sharing without stopping the game/Editor.
 $stream=[IO.FileStream]::new($Source,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
 $reader=[IO.StreamReader]::new($stream,[Text.Encoding]::UTF8,$true)
 # Bound memory and evidence size for native allocator dumps. Never duplicate a 20GB log.
 $limit=8MB
 try {
  $size=$stream.Length
  if($size -le 2*$limit){ $text=$reader.ReadToEnd() }
  else {
   $reader.Dispose();$stream=[IO.FileStream]::new($Source,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
   $binary=[IO.BinaryReader]::new($stream)
   $head=[Text.Encoding]::UTF8.GetString($binary.ReadBytes($limit))
   $stream.Seek(-$limit,[IO.SeekOrigin]::End)|Out-Null
   $tail=[Text.Encoding]::UTF8.GetString($binary.ReadBytes($limit))
   $text="[BOUNDED SAMPLES: sourceBytes=$size; first/last 8MiB; omitted middle]`n"+$head+"`n[TAIL SAMPLE]`n"+$tail
   $Name=$Name+'.bounded.txt'
   $binary.Dispose()
  }
 } finally { $reader.Dispose();$stream.Dispose() }
 # Omit command-line credentials and common SDK secret fields if present.
 $text=[regex]::Replace($text,'(?i)(-accessToken\s+)(?:"[^"]*"|\S+)','$1[REDACTED]')
 $text=[regex]::Replace($text,'(?i)(Bearer\s+)[^\s"]+','$1[REDACTED]')
 $text=[regex]::Replace($text,'(?i)("(?:accessToken|refreshToken|sessionToken|authorization|relayKey|key|connectionData|hostConnectionData)"\s*:\s*")[^"]*','$1[REDACTED]')
 [IO.File]::WriteAllText((Join-Path $target $Name),$text,[Text.UTF8Encoding]::new($false))
 $lines=$text -split "\r?\n"
 $events=@($lines | Where-Object {$_ -match '\[DD NET\]|\[M0c\]|\[M0a readiness\]|\[M0a build\]|BIND|Transport failure|NetworkManagerStartFailed|Relay allocation|Client is shutting down|snapshot|ACK|Session error'})
 [IO.File]::WriteAllLines((Join-Path $target ($Name+'.timeline.txt')),[string[]]$events,[Text.UTF8Encoding]::new($false))
}
$player=Join-Path $env:USERPROFILE 'AppData\LocalLow\DefaultCompany\Dodge&Dislodge'
Save-SafeLog (Join-Path $player 'Player.log') 'Player.log'
Save-SafeLog (Join-Path $player 'Player-prev.log') 'Player-prev.log'
Save-SafeLog $EditorLogPath 'Editor.log'
$context=[ordered]@{utc=[DateTime]::UtcNow.ToString('O');label=$Label;note='Record actions/times manually; no UDP diagnosis from TCP ping'}
try{$context.interfaces=Get-NetConnectionProfile | Select-Object InterfaceAlias,IPv4Connectivity,IPv6Connectivity}catch{$context.interfaces='Unavailable'}
$context|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $target 'network-context.json') -Encoding UTF8
Write-Output ('Saved sanitized evidence: '+$target)
Write-Output 'Keep original logs on the machine. Review redacted copies before sharing; state which PC and Wi-Fi/hotspot, and times of Join/offline/online/timeout/new room.'
