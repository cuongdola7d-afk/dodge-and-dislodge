# Open / quit / refresh the Unity Editor for this project without keys, mouse, window focus or killing Unity.
#   powershell -File "Dodge&Dislodge/scripts/Editor-Control.ps1" -Action Status|Open|Refresh|Quit
# Quit and Refresh go through Assets/Editor/EditorQuitTools.cs (request files in Temp/, results in Logs/).
# Quit is refused by the Editor when anything is unsaved; this script then exits 2 and prints the reasons.
# Exit codes: 0 done, 1 timeout/error, 2 refused (unsaved changes) or blocked (project already open/closed).
param(
  [Parameter(Mandatory=$true)][ValidateSet('Status','Open','Refresh','Quit')][string]$Action,
  [int]$TimeoutSeconds = 600,
  [string]$UnityExe = 'F:\Unity\6000.6.5f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$lock = Join-Path $project 'Temp\UnityLockfile'
function Now { Get-Date }
function Secs($t) { [math]::Round(((Get-Date) - $t).TotalSeconds, 1) }
function EditorProcesses {
  # Main Editor processes for this project (asset import workers carry -batchMode / -name AssetImportWorker).
  $norm = $project.TrimEnd('\').ToLowerInvariant()
  Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
    $c = "$($_.CommandLine)".ToLowerInvariant().Replace('/', '\')
    $c.Contains($norm) -and -not $c.Contains('assetimportworker') -and -not $c.Contains('-batchmode')
  }
}
function WaitResult($name, $since, $limit) {
  $result = Join-Path $project "Logs\$name.result"
  while (-not ((Test-Path -LiteralPath $result) -and (Get-Item -LiteralPath $result).LastWriteTime -ge $since)) {
    if (((Get-Date) - $since).TotalSeconds -gt $limit) { return $null }
    Start-Sleep -Milliseconds 300
  }
  (Get-Content -LiteralPath $result -Raw).Trim()
}
function Request($name, $limit) {
  $since = Now
  Start-Sleep -Milliseconds 50  # result timestamp must be strictly newer than the request
  New-Item -ItemType Directory -Force -Path (Join-Path $project 'Temp') | Out-Null
  Set-Content -LiteralPath (Join-Path $project "Temp\$name.request") -Value $since.ToString('o')
  WaitResult $name $since $limit
}
switch ($Action) {
  'Status' {
    $p = @(EditorProcesses)
    "editor processes: $(if ($p.Count) { ($p | ForEach-Object ProcessId) -join ', ' } else { 'none' })"
    "lockfile: $(Test-Path -LiteralPath $lock)"
    exit 0
  }
  'Open' {
    if (@(EditorProcesses).Count -gt 0) { "BLOCKED: an Editor already has this project open"; exit 2 }
    if (Test-Path -LiteralPath $lock) {
      try { [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None').Close() } catch { "BLOCKED: Temp/UnityLockfile is held by another process (batchmode?)"; exit 2 }
    }
    $t = Now
    $proc = Start-Process -FilePath $UnityExe -ArgumentList @('-projectPath', "`"$project`"") -WindowStyle Minimized -PassThru
    "started pid $($proc.Id)"
    # Ready = the Editor handled a refresh request (requests wait while compiling/importing).
    $r = $null
    while ($null -eq $r) {
      if ($proc.HasExited) { "FAILED: Editor exited during startup (code $($proc.ExitCode)); see Logs/Editor.log"; exit 1 }
      if ((Secs $t) -gt $TimeoutSeconds) { "TIMEOUT: Editor not ready after $TimeoutSeconds s (license dialog, Safe Mode or compile errors?); see Logs/Editor.log"; exit 1 }
      $r = Request 'EditorRefresh' 20
    }
    "READY after $(Secs $t) s: $r"
    exit 0
  }
  'Refresh' {
    if (@(EditorProcesses).Count -eq 0) { "BLOCKED: no Editor has this project open"; exit 2 }
    $t = Now
    $r = Request 'EditorRefresh' $TimeoutSeconds
    if ($null -eq $r) { "TIMEOUT: no refresh result after $TimeoutSeconds s"; exit 1 }
    # A refresh that started a compile: ask again; the second request is only handled once the new code is loaded.
    if ($r -like '*(compiling)*') { $r = Request 'EditorRefresh' $TimeoutSeconds; if ($null -eq $r) { "TIMEOUT: compile/reload not finished"; exit 1 } }
    "REFRESHED and ready after $(Secs $t) s: $r"
    exit 0
  }
  'Quit' {
    $p = @(EditorProcesses)
    if ($p.Count -eq 0) { "BLOCKED: no Editor has this project open"; exit 2 }
    $t = Now
    $r = Request 'QuitEditor' 120
    if ($null -eq $r) { "TIMEOUT: Editor did not answer the quit request in 120 s (busy, modal dialog or not responding); not killed"; exit 1 }
    "answer after $(Secs $t) s: $r"
    if ($r -notlike 'QUITTING*') { exit 2 }
    foreach ($e in $p) { try { (Get-Process -Id $e.ProcessId -ErrorAction Stop).WaitForExit($TimeoutSeconds * 1000) | Out-Null } catch {} }
    if (@(EditorProcesses).Count -gt 0) { "TIMEOUT: Editor still running after $TimeoutSeconds s; not killed"; exit 1 }
    "process exited after $(Secs $t) s"
    while (Test-Path -LiteralPath $lock) { if ((Secs $t) -gt $TimeoutSeconds) { "TIMEOUT: lockfile still present"; exit 1 }; Start-Sleep -Milliseconds 200 }
    "CLOSED: lockfile gone after $(Secs $t) s"
    exit 0
  }
}
