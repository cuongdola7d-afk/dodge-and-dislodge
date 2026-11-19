# Open / quit / force-quit / refresh the Unity Editor for this project without keys, mouse or window focus.
#   powershell -File "Dodge&Dislodge/scripts/Editor-Control.ps1" -Action Status|Open|Refresh|Quit|ForceQuit
# Quit and Refresh go through Assets/Editor/EditorQuitTools.cs (request files in Temp/, results in Logs/).
# Quit is refused by the Editor when anything is unsaved; this script then exits 2 and prints the reasons.
# ForceQuit tries QuitEditor first (QuitTimeoutSeconds, default 60 s); if refused or timed out, waits until
# Editor.log shows no active compile/import, runs Stop-Process, and removes Temp/UnityLockfile if still present.
# Exit codes: 0 done, 1 timeout/error, 2 refused (unsaved changes on Quit) or blocked (project already open/closed).
param(
  [Parameter(Mandatory=$true)][ValidateSet('Status','Open','Refresh','Quit','ForceQuit')][string]$Action,
  [int]$TimeoutSeconds = 600,
  [int]$QuitTimeoutSeconds = 60,
  [int]$IdleWaitSeconds = 120,
  [string]$UnityExe = 'F:\Unity\6000.6.5f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$lock = Join-Path $project 'Temp\UnityLockfile'
$projectEditorLog = Join-Path $project 'Logs\Editor.log'
$localAppEditorLog = if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log' } else { $null }
function Now { Get-Date }
function Stamp { (Get-Date).ToString('yyyy-MM-dd HH:mm:ss') }
function Secs($t) { [math]::Round(((Get-Date) - $t).TotalSeconds, 1) }
function EditorProcesses {
  # Main Editor processes for this project (asset import workers carry -batchMode / -name AssetImportWorker).
  $norm = $project.TrimEnd('\').ToLowerInvariant()
  Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
    $c = "$($_.CommandLine)".ToLowerInvariant().Replace('/', '\')
    $c.Contains($norm) -and -not $c.Contains('assetimportworker') -and -not $c.Contains('-batchmode')
  }
}
function ResolveEditorLog($procs) {
  # 1) Explicit -logFile on the running Editor command line takes precedence.
  foreach ($proc in @($procs)) {
    $cmd = "$($proc.CommandLine)"
    if ($cmd -match '(?i)-logFile\s+("([^"]+)"|(\S+))') {
      $explicit = if ($Matches[2]) { $Matches[2] } else { $Matches[3] }
      if ($explicit -and $explicit -ne '-') {
        if (-not [IO.Path]::IsPathRooted($explicit)) { $explicit = Join-Path $project $explicit }
        return @{ Path = $explicit; Checked = @($explicit); Source = 'command-line -logFile' }
      }
    }
  }
  # 2) Otherwise check both Unity 6.6 project Logs/Editor.log and Windows default %LOCALAPPDATA%\Unity\Editor\Editor.log;
  #    pick the existing file with the most recent LastWriteTime.
  $checked = @($projectEditorLog)
  if ($localAppEditorLog) { $checked += $localAppEditorLog }
  $existing = @()
  foreach ($cand in $checked) {
    if (Test-Path -LiteralPath $cand) {
      $item = Get-Item -LiteralPath $cand -ErrorAction SilentlyContinue
      if ($item -and -not $item.PSIsContainer) { $existing += $item }
    }
  }
  if ($existing.Count -eq 0) {
    return @{ Path = $null; Checked = $checked; Source = 'none' }
  }
  $newest = $existing | Sort-Object LastWriteTime -Descending | Select-Object -First 1
  return @{ Path = $newest.FullName; Checked = $checked; Source = 'newest existing candidate' }
}
function ReadLogTailStrict($path, $lineCount) {
  if (-not $path -or -not (Test-Path -LiteralPath $path)) {
    return @{ Ok = $false; Error = "log file not found: $path"; Lines = @() }
  }
  $fs = $null
  $sr = $null
  try {
    $fs = [IO.File]::Open($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
    if ($fs.Length -le 0) {
      return @{ Ok = $false; Error = "log file is empty (0 bytes): $path"; Lines = @() }
    }
    $readBytes = [Math]::Min($fs.Length, 32768)
    $fs.Seek(-$readBytes, [IO.SeekOrigin]::End) | Out-Null
    $sr = New-Object IO.StreamReader($fs)
    $text = $sr.ReadToEnd()
    $lines = $text -split "`r?`n"
    if ($lines.Count -gt $lineCount) { $lines = $lines[($lines.Count - $lineCount)..($lines.Count - 1)] }
    return @{ Ok = $true; Error = $null; Lines = $lines }
  } catch {
    return @{ Ok = $false; Error = $_.Exception.Message; Lines = @() }
  } finally {
    if ($sr) { $sr.Dispose() }
    if ($fs) { $fs.Dispose() }
  }
}
function GetEditorLogState($logPath) {
  if (-not $logPath -or -not (Test-Path -LiteralPath $logPath)) {
    return @{ State = 'UNSAFE'; Detail = "Editor.log not found: $logPath" }
  }
  try {
    $item = Get-Item -LiteralPath $logPath -ErrorAction Stop
  } catch {
    return @{ State = 'UNSAFE'; Detail = "Cannot inspect Editor.log ($logPath): $($_.Exception.Message)" }
  }
  $read = ReadLogTailStrict $logPath 30
  if (-not $read.Ok) {
    return @{ State = 'UNSAFE'; Detail = "Cannot read Editor.log ($logPath): $($read.Error)" }
  }
  if (((Get-Date) - $item.LastWriteTime).TotalSeconds -lt 3) {
    return @{ State = 'BUSY'; Detail = "Editor.log updated <3 s ago ($($item.LastWriteTime.ToString('HH:mm:ss')))" }
  }
  $tail = $read.Lines
  $lastStart = -1
  $lastDone = -1
  for ($i = 0; $i -lt $tail.Count; $i++) {
    $line = $tail[$i]
    if ($line -match 'Compiling |Begin MonoManager ReloadAssembly|Start importing |Updating Assets/|Rebuilding Library|Compilation started') { $lastStart = $i }
    if ($line -match 'Compilation finished|Completed reload|Refresh completed|Done importing|End MonoManager ReloadAssembly') { $lastDone = $i }
  }
  if ($lastStart -gt $lastDone) {
    return @{ State = 'BUSY'; Detail = "Unfinished compile/import entry at tail of Editor.log" }
  }
  return @{ State = 'IDLE'; Detail = "Editor.log readable, quiet >=3 s, no active compile/import ($logPath)" }
}
function WaitForIdleBeforeKill($procs, $limit) {
  $resolved = ResolveEditorLog $procs
  if (-not $resolved.Path) {
    "[$(Stamp)] ABORT (UNSAFE): No Editor.log found (checked: $($resolved.Checked -join '; ')); refusing to kill."
    return $false
  }
  "[$(Stamp)] Inspecting Editor.log ($($resolved.Source)): $($resolved.Path)"
  $w = Now
  while ($true) {
    if (@(EditorProcesses).Count -eq 0) { return $true }
    $st = GetEditorLogState $resolved.Path
    if ($st.State -eq 'IDLE') {
      "[$(Stamp)] SAFE TO KILL: $($st.Detail)"
      return $true
    }
    if ($st.State -eq 'UNSAFE') {
      "[$(Stamp)] ABORT (UNSAFE): $($st.Detail); refusing to kill."
      return $false
    }
    if ((Secs $w) -gt $limit) {
      "[$(Stamp)] ABORT: Editor still busy after $limit s ($($st.Detail)); refusing to kill."
      return $false
    }
    "[$(Stamp)] Waiting for Unity compile/import to finish ($(Secs $w) s / $limit s): $($st.Detail)"
    Start-Sleep -Seconds 2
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
  'ForceQuit' {
    $p = @(EditorProcesses)
    if ($p.Count -eq 0) { "BLOCKED: no Editor has this project open"; exit 2 }
    $t = Now
    $pids = ($p | ForEach-Object ProcessId) -join ', '
    "[$(Stamp)] STEP 1/4: Trying safe QuitEditor request on PID(s) $pids (timeout $QuitTimeoutSeconds s)..."
    $r = Request 'QuitEditor' $QuitTimeoutSeconds
    $killReason = $null
    if ($r -like 'QUITTING*') {
      "[$(Stamp)] Safe quit accepted after $(Secs $t) s: $r. Waiting for process exit..."
      foreach ($e in $p) { try { (Get-Process -Id $e.ProcessId -ErrorAction Stop).WaitForExit($QuitTimeoutSeconds * 1000) | Out-Null } catch {} }
      if (@(EditorProcesses).Count -eq 0) {
        $lw = Now
        while ((Test-Path -LiteralPath $lock) -and ((Secs $lw) -le 15)) { Start-Sleep -Milliseconds 200 }
        if (-not (Test-Path -LiteralPath $lock)) {
          "[$(Stamp)] CLOSED cleanly via QuitEditor after $(Secs $t) s (no kill needed)"
          exit 0
        }
        Remove-Item -LiteralPath $lock -Force -ErrorAction SilentlyContinue
        "[$(Stamp)] CLOSED cleanly via QuitEditor after $(Secs $t) s; removed lingering Temp/UnityLockfile"
        exit 0
      }
      $killReason = "Editor accepted QUITTING but did not exit within $QuitTimeoutSeconds s"
    } elseif ($null -eq $r) {
      $killReason = "Editor did not respond to QuitEditor within $QuitTimeoutSeconds s"
    } else {
      $killReason = "Editor refused QuitEditor: $r"
    }
    "[$(Stamp)] STEP 2/4: Safe quit did not close Editor ($killReason). Checking Editor.log for active compile/import..."
    if (-not (WaitForIdleBeforeKill $p $IdleWaitSeconds)) {
      exit 1
    }
    $p = @(EditorProcesses)
    if ($p.Count -eq 0) {
      "[$(Stamp)] Editor already exited while waiting for idle."
    } else {
      $pids = ($p | ForEach-Object ProcessId) -join ', '
      $killTime = Stamp
      "[$(Stamp)] STEP 3/4: Stopping Unity Editor PID(s) $pids (Stop-Process -Force) — reason: $killReason"
      foreach ($e in $p) { Stop-Process -Id $e.ProcessId -Force -ErrorAction SilentlyContinue }
      $kw = Now
      while ((@(EditorProcesses).Count -gt 0) -and ((Secs $kw) -le 30)) { Start-Sleep -Milliseconds 200 }
      if (@(EditorProcesses).Count -gt 0) {
        "[$(Stamp)] FAILED: Editor process still running 30 s after Stop-Process"
        exit 1
      }
      "[$(Stamp)] STEP 4/4: Process stopped. Checking Temp/UnityLockfile..."
      $lw = Now
      while ((Test-Path -LiteralPath $lock) -and ((Secs $lw) -le 3)) { Start-Sleep -Milliseconds 200 }
      if (Test-Path -LiteralPath $lock) {
        Remove-Item -LiteralPath $lock -Force
        "[$(Stamp)] Removed stale Temp/UnityLockfile"
      } else {
        "[$(Stamp)] Temp/UnityLockfile already gone"
      }
      "[$(Stamp)] FORCE-CLOSED: killed Unity PID(s) $pids at $killTime; reason: $killReason"
      exit 0
    }
    if (Test-Path -LiteralPath $lock) {
      Remove-Item -LiteralPath $lock -Force -ErrorAction SilentlyContinue
      "[$(Stamp)] Removed stale Temp/UnityLockfile"
    }
    "[$(Stamp)] CLOSED after $(Secs $t) s"
    exit 0
  }
}
