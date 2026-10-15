$ErrorActionPreference='Stop'
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Capture-M6aRelayTrace.ps1') -Raw
$tokens=$null;$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseInput($source,[ref]$tokens,[ref]$errors)
if($errors.Count){throw ($errors | Out-String)}
$testRoot=Join-Path $env:TEMP ('DDCaptureTests-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
$fakeExe=Join-Path $testRoot 'DodgeDislodge.exe';Set-Content -LiteralPath $fakeExe -Value 'mock'
$monitorFunction=$ast.Find({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Invoke-Monitor'},$true).Extent.Text
$mock=@'
function Invoke-Monitor([string[]]$Arguments){
 $global:calls+=($Arguments -join ' ')
 switch($Arguments[0]){
 'status' {
  if($global:scenario -eq 'active'){return 'Packet Monitor is running. Other.etl'}
  if($global:scenario -eq 'unknown'){return 'Unknown localized response'}
  if($global:running){
   $global:statusAfterStart++
   if($global:scenario -eq 'hijack' -and $global:startCount -eq 2 -and $global:statusAfterStart -gt 1){return 'Packet Monitor is running. C:\other.etl'}
   return ('Packet Monitor is running. Log file: '+$global:etl)
  }
  return "Packet Monitor is not running."
 }
 'filter' {
  if($Arguments[1] -eq 'list'){
   if($global:scenario -eq 'filters'){return 'OtherFilter UDP'}
   if($global:filter){return $global:filter};return $(if($global:scenario -eq 'filter-none-format'){'Packet Filters: None'}else{'No filters.'})
  }
  if($Arguments[1] -eq 'add'){$global:filter=$Arguments -join ' ';return 'Added'}
  if($Arguments[1] -eq 'remove'){$global:filter=$null;return 'Removed'}
 }
 'start' {
  if($Arguments[1] -eq 'help'){return 'mock help'}
  $idx=[Array]::IndexOf($Arguments,'--file-name');$global:etl=$Arguments[$idx+1]
  $global:startCount++;$global:statusAfterStart=0
  Set-Content -LiteralPath $global:etl -Value 'mock etl'
  $global:running=$true;return 'Started'
 }
 'stop' {$global:running=$false;return 'Stopped'}
 'counters' {return 'mock counters'}
 'etl2pcap' {
  $bytes=[Collections.Generic.List[byte]]::new();$bytes.AddRange([byte[]](10,13,13,10,28,0,0,0,77,60,43,26,1,0,0,0,255,255,255,255,255,255,255,255,28,0,0,0))
  if($Arguments[1] -like '*packet-selftest.etl' -and $global:scenario -ne 'raw-zero'){$bytes.AddRange([byte[]](6,0,0,0,12,0,0,0,12,0,0,0))}
  [IO.File]::WriteAllBytes($Arguments[3],$bytes.ToArray());return 'Converted'
 }
 'etl2txt' {Set-Content -LiteralPath $Arguments[3] -Value 'mock';return 'Converted'}
 }
 throw ('Unexpected mocked command '+($Arguments -join ' '))
}
function Start-Process {
 param($FilePath,$WorkingDirectory,$ArgumentList,$WindowStyle,[switch]$PassThru)
 $path=$ArgumentList[-1].Trim('"')
 Set-Content -LiteralPath $path -Value '[DD NET] attempt=1 kind=create step=SDK-configuration type=DA role=Host relayEndpoint=192.0.2.77:45678'
 if($global:scenario -eq 'locked-log'){$global:lockedLog=[IO.FileStream]::new($path,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None)}
 $obj=[pscustomobject]@{Id=123;HasExited=$true};$obj | Add-Member -MemberType ScriptMethod -Name Refresh -Value {};return $obj
}
'@
$fixture=$source.Replace($monitorFunction,$mock)
$fixture=($fixture -split "\r?\n" | Where-Object {$_ -notmatch '^\$principal=' -and $_ -notmatch '^if\(-not \$principal'}) -join [Environment]::NewLine
$fixturePath=Join-Path $testRoot 'fixture.ps1';Set-Content -LiteralPath $fixturePath -Value $fixture -Encoding UTF8
foreach($case in @('normal','filter-none-format','active','unknown','filters','raw-zero','hijack','mismatch','locked-log')){
 $global:scenario=$case;$global:calls=@();$global:running=$false;$global:filter=$null;$global:startCount=0;$global:statusAfterStart=0;$global:lockedLog=$null
 $arguments=@{GameExecutable=$fakeExe;OutputDirectory=$testRoot;Label=$case;Seconds=10;PostStopLogReadWaitSeconds=1}
 if($case -eq 'mismatch'){$arguments.RelayIp='192.0.2.1';$arguments.RelayPort=37001}
 $failed=$false
 try {& $fixturePath @arguments | Out-Null}catch{$failed=$true;if($case -notin @('active','unknown','filters','raw-zero')){throw}}
 finally {if($null -ne $global:lockedLog){$global:lockedLog.Dispose();$global:lockedLog=$null}}
 if($case -in @('active','unknown','filters')){
  if(-not $failed -or @($global:calls | Where-Object {$_ -match '^(stop|start --|filter (add|remove))'}).Count){throw "Unsafe preflight $case"}
 }elseif($case -eq 'raw-zero'){
  if(-not $failed -or $global:startCount -ne 1){throw 'Zero-packet self-test did not abort before game capture'}
 }elseif($case -eq 'hijack'){
  if(@($global:calls | Where-Object {$_ -eq 'stop'}).Count -ne 1 -or @($global:calls | Where-Object {$_ -eq 'filter remove'}).Count -ne 1){throw 'Stopped/removed unrelated capture'}
 }else{
  if($global:calls -notcontains 'stop' -or $global:calls -notcontains 'filter remove'){throw 'Owned cleanup missing'}
  $dir=Get-ChildItem -LiteralPath $testRoot -Directory | Where-Object {$_.Name.StartsWith($case+'-')} | Select-Object -Last 1
  $json=Get-Content -LiteralPath (Join-Path $dir.FullName 'current-relay-endpoints.json') -Raw | ConvertFrom-Json
  if($case -eq 'locked-log'){
   $read=Get-Content -LiteralPath (Join-Path $dir.FullName 'game-log-read-status.json') -Raw | ConvertFrom-Json
   if($read.sharedReadSucceeded -or -not $read.available){throw 'Locked game log was not retained as pending evidence'}
  }else{
   if($json.endpoints[0].ip -ne '192.0.2.77' -or $json.endpoints[0].port -ne 45678){throw 'Not current endpoint'}
   if($json.endpoints[0].coveredByCaptureFilter -ne ($case -notin @('mismatch'))){throw 'Filter coverage incorrect'}
  }
  if($json.packetBlocks -ne 0){throw 'Empty pcap falsely accepted'}
 }
 Write-Output "PASS $case (MOCKED, not live capture)"
}
Write-Output "Fixtures retained: $testRoot"

