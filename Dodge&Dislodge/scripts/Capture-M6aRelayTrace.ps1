param(
 [ValidatePattern('^[A-Za-z0-9_-]{1,32}$')][string]$Label='m6a-wifi-rejoin',
 [ValidateRange(10,300)][int]$Seconds=180,
 [ValidateRange(1,30)][int]$PostStopLogReadWaitSeconds=5,
 [string]$GameExecutable=(Join-Path $PSScriptRoot 'DodgeDislodge.exe'),
 [System.Net.IPAddress]$RelayIp, # Optional explicit restriction; never default to an old endpoint.
 [ValidateRange(0,65535)][int]$RelayPort=0,
 [string]$OutputDirectory=(Join-Path $env:USERPROFILE 'Desktop\M6aRelayEvidence')
)
# Laptop-only opt-in capture; never run automatically by Unity/build. No firewall/transport changes.
$ErrorActionPreference='Stop'
$principal=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if(-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Run this capture helper in PowerShell as Administrator on the laptop.'}
$monitor=Join-Path $env:SystemRoot 'System32\pktmon.exe'
function Invoke-Monitor([string[]]$Arguments){
 $response=(& $monitor @Arguments 2>&1 | Out-String)
 if($LASTEXITCODE -ne 0){throw $response}
 return $response
}
function Test-MonitorIdleStatus([string]$StatusText){
 # Whitelist the complete idle response, not a substring in an active/unknown report.
 # Out-String appends a newline; Trim also accepts surrounding console whitespace.
 if([string]::IsNullOrWhiteSpace($StatusText)){return $false}
 return $StatusText.Trim() -match '^(?:Packet Monitor is not running|Packet Monitor is not active|not active)\.?$'
}
function Test-MonitorHasNoFilters([string]$FilterText){
 # Windows builds observed in this project return either of these complete forms.
 # Reject mixed/additional text so we never clear somebody else's filters.
 if([string]::IsNullOrWhiteSpace($FilterText)){return $false}
 return $FilterText.Trim() -match '(?is)^(?:No filters\.?|Packet Filters:\s*None)\s*$'
}
function Get-MonitorPacketCount([string]$CapturePath){
 # Inspect block headers only; an exported pcapng can contain metadata but zero packets.
 $stream=[IO.File]::OpenRead($CapturePath)
 $reader=[IO.BinaryReader]::new($stream)
 $count=0
 try {
  while($stream.Position -lt $stream.Length){
   $begin=$stream.Position
   if($stream.Length-$begin -lt 12){throw 'Truncated pcapng block header.'}
   $kind=$reader.ReadUInt32();$size=$reader.ReadUInt32()
   if($size -lt 12 -or $size % 4 -ne 0 -or $size -gt $stream.Length-$begin){throw 'Invalid pcapng block length.'}
   if($kind -eq 0x0A0D0D0A){
    if($size -lt 28 -or $reader.ReadUInt32() -ne 0x1A2B3C4D){throw 'Unsupported or invalid pcapng byte order.'}
   } elseif($kind -eq 6 -or $kind -eq 3 -or $kind -eq 2){$count++}
   $stream.Position=$begin+$size-4
   if($reader.ReadUInt32() -ne $size){throw 'Invalid pcapng block trailer.'}
  }
  return $count
 } finally {$reader.Dispose()}
}
if(-not (Test-Path -LiteralPath $GameExecutable -PathType Leaf)){throw 'GameExecutable must point to the current M6aWindows/DodgeDislodge.exe.'}
$GameExecutable=(Resolve-Path -LiteralPath $GameExecutable).Path
if(($null -ne $RelayIp) -ne ($RelayPort -gt 0)){throw 'Supply BOTH RelayIp and RelayPort, or neither for current-run discovery.'}
$status=Invoke-Monitor @('status')
if(-not (Test-MonitorIdleStatus $status)){throw 'Cannot confirm PktMon is idle; existing capture was left unchanged.'}
$filters=Invoke-Monitor @('filter','list')
if(-not (Test-MonitorHasNoFilters $filters)){throw 'Existing/unknown filters detected; they were left unchanged. Use a separate scoped capture.'}
$stamp=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8)
$target=Join-Path $OutputDirectory ($Label+'-'+$stamp)
New-Item -ItemType Directory -Path $target | Out-Null
$filterName='DDM6a_'+$stamp
$etl=Join-Path $target 'relay.etl'
$gameLog=Join-Path $target 'game.log'
$preflightEtl=Join-Path $target 'packet-selftest.etl'
$preflightPcap=Join-Path $target 'packet-selftest.pcapng'
$status | Set-Content -LiteralPath (Join-Path $target 'preflight-status.txt')
$filters | Set-Content -LiteralPath (Join-Path $target 'preflight-filters.txt')
(Get-Item -LiteralPath $monitor).VersionInfo.FileVersion | Set-Content -LiteralPath (Join-Path $target 'pktmon-version.txt')
Invoke-Monitor @('start','help') | Set-Content -LiteralPath (Join-Path $target 'pktmon-start-help.txt')
$context=[ordered]@{helperRevision='20261015-packet-selftest-shared-log';startUtc=[DateTime]::UtcNow.ToString('O');label=$Label;filterMode=$(if($RelayIp){'explicit-UDP-endpoint'}else{'UDP-discovery-no-fixed-IP-or-port'});captureComponents='all';captureFlags='installed-default';seconds=$Seconds;packetBytes=128;maximumFileMiB=16;gameExecutable=$GameExecutable;gameLog=$gameLog;note='UDP discovery includes other applications. No TCP HTTP capture. A known UDP marker validates raw packet logging before game launch. Current game log supplies actual Relay endpoints; no BIND decryption.'}
$ownedFilter=$false;$ownedCapture=$false;$ownFilterSnapshot=$null
try {
 # The self-test has its own generic UDP filter. Never send a marker to a real
 # Relay endpoint merely to satisfy an optional endpoint-specific filter.
 Invoke-Monitor @('filter','add',($filterName+'_selftest'),'-t','UDP') | Out-Null
 $ownedFilter=$true
 $ownFilterSnapshot=Invoke-Monitor @('filter','list')
 $ownFilterSnapshot | Set-Content -LiteralPath (Join-Path $target 'capture-filters.txt')
 # Verify RAW packet events, not just counters, before spending a GUI reproduction.
 # Use the installed default flags (documented/help reports 0x012) and all components;
 # the previous NIC-only run counted traffic but wrote metadata-only ETL.
 $selfStart=Invoke-Monitor @('start','--capture','--type','all','--comp','all','--pkt-size','128','--file-name',$preflightEtl,'--file-size','1','--log-mode','circular')
 $selfStart | Set-Content -LiteralPath (Join-Path $target 'packet-selftest-start.txt')
 $selfStatus=Invoke-Monitor @('status')
 $selfStatus | Set-Content -LiteralPath (Join-Path $target 'packet-selftest-status.txt')
 if($selfStatus.IndexOf($preflightEtl,[StringComparison]::OrdinalIgnoreCase) -lt 0){throw 'Cannot confirm owned packet self-test capture. It was not stopped automatically.'}
 try {
  $marker=[Text.Encoding]::ASCII.GetBytes('DD-PKTMON-SELFTEST')
  $udp=[Net.Sockets.UdpClient]::new()
  try {[void]$udp.Send($marker,$marker.Length,'192.0.2.1',9)} finally {$udp.Dispose()}
  Start-Sleep -Milliseconds 500
  Invoke-Monitor @('counters') | Set-Content -LiteralPath (Join-Path $target 'packet-selftest-counters.txt')
 } finally {
  $selfStopStatus=Invoke-Monitor @('status')
  $selfStopStatus | Set-Content -LiteralPath (Join-Path $target 'packet-selftest-pre-stop-status.txt')
  if($selfStopStatus.IndexOf($preflightEtl,[StringComparison]::OrdinalIgnoreCase) -ge 0){Invoke-Monitor @('stop') | Set-Content -LiteralPath (Join-Path $target 'packet-selftest-stop.txt')}
  elseif(-not (Test-MonitorIdleStatus $selfStopStatus)){throw 'Packet self-test capture identity changed; it was NOT stopped.'}
 }
 Invoke-Monitor @('etl2pcap',$preflightEtl,'--out',$preflightPcap) | Out-Null
 $selfPacketCount=Get-MonitorPacketCount $preflightPcap
 [ordered]@{packetBlocks=$selfPacketCount;usable=($selfPacketCount -gt 0);markerDestination='192.0.2.1:9';note='Known marker only validates PktMon raw-event logging; it is not Relay evidence.'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $target 'packet-selftest-validation.json') -Encoding UTF8
 if($selfPacketCount -eq 0){throw 'PktMon counted/started but wrote zero raw packet blocks in its self-test. Game was NOT launched; preserve this folder.'}
 $afterSelfTestFilters=Invoke-Monitor @('filter','list')
 if($afterSelfTestFilters -cne $ownFilterSnapshot -or -not (Test-MonitorIdleStatus (Invoke-Monitor @('status')))){throw 'Self-test filter ownership changed; filters were left unchanged.'}
 Invoke-Monitor @('filter','remove') | Out-Null
 $ownedFilter=$false
 $filterArgs=@('filter','add',$filterName,'-t','UDP')
 if($RelayIp){$filterArgs+=@('-i',$RelayIp.ToString(),'-p',[string]$RelayPort)}
 Invoke-Monitor $filterArgs | Out-Null
 $ownedFilter=$true
 $ownFilterSnapshot=Invoke-Monitor @('filter','list')
 $ownFilterSnapshot | Set-Content -LiteralPath (Join-Path $target 'capture-filters.txt')
 # Actual bounded capture uses the exact configuration proven by the self-test.
 $startResponse=Invoke-Monitor @('start','--capture','--type','all','--comp','all','--pkt-size','128','--file-name',$etl,'--file-size','16','--log-mode','circular')
 $ownedCapture=$true
 $startResponse | Set-Content -LiteralPath (Join-Path $target 'start.txt')
 $captureStatus=Invoke-Monitor @('status')
 $captureStatus | Set-Content -LiteralPath (Join-Path $target 'capture-status.txt')
 if($captureStatus.IndexOf($etl,[StringComparison]::OrdinalIgnoreCase) -lt 0){throw 'Cannot confirm owned capture file in status. No automatic stop of unknown capture; inspect saved status.'}
 $game=Start-Process -FilePath $GameExecutable -WorkingDirectory (Split-Path -Parent $GameExecutable) -ArgumentList @('-dd-profile','m0a_windows','-dd-name','PlayerB','-logFile',('"'+$gameLog+'"')) -WindowStyle Normal -PassThru
 $context.gamePid=$game.Id
 $context.gameLaunchUtc=[DateTime]::UtcNow.ToString('O')
 Write-Output ('Capture started UTC '+$context.startUtc+'. Game opened with a fresh game.log. Try Create -> Leave -> Create until success and failure observed; close game when done. Automatically stops in '+$Seconds+'s.')
 $timer=[Diagnostics.Stopwatch]::StartNew()
 while($timer.Elapsed.TotalSeconds -lt $Seconds){
  $game.Refresh();if($game.HasExited){break}
  if((Test-Path -LiteralPath $gameLog) -and (Get-Item -LiteralPath $gameLog).Length -gt 16777216){Write-Warning 'Game log exceeded16MiB; capture ending. Close game manually; log retained.';break}
  Start-Sleep -Milliseconds 250
 }
} finally {
 if($ownedCapture){
  $nowStatus=Invoke-Monitor @('status')
  $nowStatus | Set-Content -LiteralPath (Join-Path $target 'pre-stop-status.txt')
  if($nowStatus.IndexOf($etl,[StringComparison]::OrdinalIgnoreCase) -ge 0){
   try {Invoke-Monitor @('counters') | Set-Content -LiteralPath (Join-Path $target 'counters.txt')}
   finally {Invoke-Monitor @('stop') | Set-Content -LiteralPath (Join-Path $target 'stop.txt')}
  } elseif(-not (Test-MonitorIdleStatus $nowStatus)){Write-Warning 'Capture identity changed/unknown: NOT stopping it.'}
 }
 if($ownedFilter){
  # Installed pktmon removes all filters; only clear when this remains the sole owned filter.
  $current=Invoke-Monitor @('filter','list')
  if($ownFilterSnapshot -ne $null -and $current -ceq $ownFilterSnapshot -and (Test-MonitorIdleStatus (Invoke-Monitor @('status')))){Invoke-Monitor @('filter','remove') | Out-Null}
  else {Write-Output ('Filters left unchanged; review/remove only '+$filterName+' after capture.')}
 }
 $context.stopUtc=[DateTime]::UtcNow.ToString('O');$context | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $target 'context.json') -Encoding UTF8
}
Invoke-Monitor @('etl2pcap',$etl,'--out',(Join-Path $target 'relay.pcapng')) | Out-Null
Invoke-Monitor @('etl2txt',$etl,'--out',(Join-Path $target 'relay.txt')) | Out-Null
$packetCount=Get-MonitorPacketCount (Join-Path $target 'relay.pcapng')
[ordered]@{packetBlocks=$packetCount;usableForPacketTimeline=($packetCount -gt 0);note='Packet count alone does not prove it overlaps a failing Join; compare context UTC and both Unity logs.'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $target 'capture-validation.json') -Encoding UTF8
Write-Output ('Saved scoped capture: '+$target+'; packet blocks='+$packetCount)
if($packetCount -eq 0){Write-Warning 'NO PACKETS RECORDED. Keep start/status/help/counters files. This is NOT evidence of no network response; do not treat this capture as a DTLS/BIND trace.'}
$endpoints=@();$gameLogRead=[ordered]@{path=$gameLog;available=$false;sharedReadSucceeded=$false;gameStillRunning=$false;attempts=0;error=$null}
if($null -ne $game){try {$game.Refresh();$gameLogRead.gameStillRunning=-not $game.HasExited}catch{$gameLogRead.error='Cannot refresh game process: '+$_.Exception.Message}}
if(Test-Path -LiteralPath $gameLog){
 $gameLogRead.available=$true;$deadline=[DateTime]::UtcNow.AddSeconds($PostStopLogReadWaitSeconds);$logLines=$null
 do {
  $gameLogRead.attempts++
  try {
   # Unity may still own -logFile after capture timeout. Read with explicit sharing;
   # failure is recorded but never invalidates the already-saved ETL/pcap evidence.
   $stream=[IO.FileStream]::new($gameLog,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
   try {$reader=[IO.StreamReader]::new($stream);try {$logLines=@();while(-not $reader.EndOfStream){$logLines+=$reader.ReadLine()}}finally{$reader.Dispose()}}finally{if($null -ne $stream){$stream.Dispose()}}
   $gameLogRead.sharedReadSucceeded=$true;break
  } catch [IO.IOException] {$gameLogRead.error=$_.Exception.Message;if([DateTime]::UtcNow -lt $deadline){Start-Sleep -Milliseconds 250}}
 } while([DateTime]::UtcNow -lt $deadline)
 if($gameLogRead.sharedReadSucceeded){foreach($line in $logLines){
  if($line -match '\[DD NET\].*attempt=(\d+).*step=SDK-configuration.*relayEndpoint=(\S+)'){
   $attempt=$Matches[1];$endpoint=$Matches[2]
   if($endpoint -match '^([^:]+):(\d+)$'){
    $ip=$Matches[1];$port=[int]$Matches[2]
    $covered=($null -eq $RelayIp) -or ($ip -eq $RelayIp.ToString() -and $port -eq $RelayPort)
    $endpoints+= [pscustomobject]@{attempt=$attempt;ip=$ip;port=$port;coveredByCaptureFilter=$covered;wiresharkDisplayFilter="ip.addr == $ip && udp.port == $port"}
   } else {Write-Warning ('Endpoint format needs manual verification: '+$endpoint)}
  }
 }}
}
$gameLogRead | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $target 'game-log-read-status.json') -Encoding UTF8
@{endpoints=@($endpoints);packetBlocks=$packetCount;endpointVerification='Filter coverage from CURRENT game.log only; actual matching packets must be checked in pcapng, not inferred from total count.'} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $target 'current-relay-endpoints.json') -Encoding UTF8
if($endpoints.Count -eq 0){Write-Warning 'No valid current Relay endpoint found; capture is NOT yet verified against a Create attempt.'}
if(-not $gameLogRead.sharedReadSucceeded){Write-Warning 'game.log remained unavailable for shared reading. ETL/pcap were retained; endpoint extraction is pending and did not abort post-processing.'}
if($gameLogRead.gameStillRunning){Write-Warning 'Game was still running when capture ended. This is NOT a normal-close run; close it normally or record any Task Manager termination.'}
if(@($endpoints | Where-Object {-not $_.coveredByCaptureFilter}).Count -gt 0){Write-Warning 'ENDPOINT MISMATCH: explicit filter missed an endpoint. Retain evidence; repeat with UDP discovery.'}
Write-Output 'Close game normally before packaging this folder. Keep game.log, ETL, pcapng, status, counters and endpoint JSON together. This capture cannot decrypt BIND inside DTLS.'
