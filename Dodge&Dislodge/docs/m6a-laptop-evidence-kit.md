# M6a laptop evidence kit — 2026-10-15

## Scope and current endpoint
Use the existing diagnostic player build bbf08d370d134f538c829321ad0bc618. No runtime rebuild/configuration change.
Capture-M6aRelayTrace.ps1 first runs a short raw-packet self-test, then starts capture BEFORE launching the game with a unique game.log. Output names include UTC seconds and a GUID suffix; existing directories are never reused. If the self-test produces zero raw packet blocks, the game is not launched and that diagnostic folder must be retained.
Relay IP and port defaults have been removed. The initial filter is UDP on NICs, any address/port. This deliberately includes unrelated UDP (e.g. DNS/QUIC); close unnecessary apps. It is NOT a Relay-only capture. Capture is limited to128 bytes/packet and16MiB circular ETL, maximum300s; circular overwrite can discard early events.
The game logs each actual SDK-configuration endpoint. current-relay-endpoints.json records the CURRENT run's attempt/IP/port and Wireshark display filter. coveredByCaptureFilter proves filter coverage only, not that matching packets exist. Inspect the pcapng against these endpoints and UTC windows; total packet count is not Relay evidence.
Explicit -RelayIp/-RelayPort remains optional, both required together, with mismatch warning after capture. Do not use this mode for first discovery or reuse an old endpoint.

## PktMon safety
Exact recognized idle replies include “Packet Monitor is not running.”, “Packet Monitor is not active.” and “not active.” with optional period/whitespace. Active, mixed, localized unknown or command failure is refused.
Exact recognized empty-filter replies are `No filters[.]` and `Packet Filters: None`. Pre-existing, mixed or unknown filter output causes refusal without mutation. After starting, status must contain the unique full ETL path before game launch; otherwise fail closed.
At cleanup, stop only if current status still names this ETL. If replaced/unknown, do NOT stop that capture.
This installed pktmon filter remove supports only removing ALL filters. Therefore removal is allowed only when idle and the complete filter listing exactly equals the sole owned filter snapshot (preflight required no filters). Otherwise leave filters untouched. Do not run another capture/filter editor concurrently; PktMon has no atomic ownership transaction.
No ETL/log/filter belonging to an earlier run is deleted. Do NOT manually run pktmon stop/filter remove to bypass a blocked preflight.
At the limit capture stops, but game is not killed. A live `game.log` is read with explicit read/write/delete sharing and bounded retries; sharing failure is saved in `game-log-read-status.json` and does not discard ETL/pcap. Close game normally before packaging. If collection ends before Create completes, keep evidence but do not claim it covers that outcome.
Game is launched visibly because GUI testing is explicitly requested; the helper requires elevated PowerShell and the child inherits that elevation. Do not compare this new capture run to a non-elevated run as though privilege context were identical.

## Laptop commands (one command per block)
Copy the updated Capture-M6aRelayTrace.ps1 from EvidenceKit next to DodgeDislodge.exe in your current complete M6aWindows folder. Close previous game instances. Stay on FPT Wi-Fi, VPN/WARP off.
Open Windows PowerShell as Administrator.

1. Enter the actual game folder when prompted (example E:\M6aWindows; not the exe path):
```powershell
$gameFolder = Read-Host 'M6aWindows folder containing DodgeDislodge.exe'
```

2.
```powershell
Set-Location -LiteralPath $gameFolder
```

3. Verify file:
```powershell
Get-Item -LiteralPath .\DodgeDislodge.exe, .\Capture-M6aRelayTrace.ps1
```

4. Read-only status:
```powershell
pktmon status
```

5. Read-only filters:
```powershell
pktmon filter list
```

6. Start combined run; game opens automatically, capture starts first:
```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Capture-M6aRelayTrace.ps1 -GameExecutable .\DodgeDislodge.exe -Label m6a-fpt-create -Seconds 180
```

In game: Create, wait for Lobby success, Leave, Create again. Repeat manually until success AND NetworkManagerStartFailed are captured, then close game normally. No editor/second peer is required for this Create-only experiment. Do not click Cancel during the attempt being measured. If all succeed, record that honestly; a second run uses the same command and gets a NEW folder/log. Do not force a failure or change network. If the180s limit ends first, stop new attempts and close game before packaging.

7. After the helper ends AND game is closed, select latest run (check printed path matches):
```powershell
$run = Get-ChildItem -LiteralPath "$env:USERPROFILE\Desktop\M6aRelayEvidence" -Directory -Filter 'm6a-fpt-create-*' | Sort-Object CreationTimeUtc -Descending | Select-Object -First 1
```

8.
```powershell
$run.FullName
```

9. Add observed actions/results, e.g. Create1 OK / Create2 FAIL, approximate local times:
```powershell
Read-Host 'FPT Wi-Fi; no VPN. Describe Create results and local times' | Add-Content -LiteralPath (Join-Path $run.FullName 'user-notes.txt')
```

10. Create ZIP beside that run, no -Force (existing ZIP refuses overwrite):
```powershell
Compress-Archive -LiteralPath $run.FullName -DestinationPath ($run.FullName + '.zip')
```

Send the ZIP. Keep the original directory. If blocked, send the exact console error plus saved preflight/status/help files; do not stop another capture or remove filters yourself.
pcapng contains encrypted network data and possibly other apps' UDP; share as debugging evidence, not public upload.

## Proven source of 1000ms / 2
Installed packages: NGO2.13.3, MPS2.3.3, UTP6.6.0.
UTP Runtime/NetworkParams.cs:31/39 defaults ConnectTimeoutMS1000, MaxConnectAttempts60; DisconnectTimeoutMS30000 at47.
NGO UnityTransport initializes its fields from these constants, then supplies them to NetworkSettings. MPS DistributedAuthorityTransport inherits UnityTransport; it adds DA connection payload/topology, not a2-attempt default.
Project Assets/Editor/M0cProjectTools.cs:39 explicitly saves DisconnectTimeoutMS4000 / ConnectTimeoutMS1000 / MaxConnectAttempts2 onto both transports when preparing M0c assets. The comment targets the default30s disconnect versus recovery window. docs/m0c-testing.md explicitly records1s x2 for recovery behavior.
Assets/Scripts/M0c/M0cSessionRecovery.cs:69 also applies these values within recovery scopes, saves previous values and restores them after stopping. This is runtime recovery setup, not merely an offline fixture.
M0cRegressionChecks uses1234/17 as sentinels and verifies restoration; those are test-only, not the source of2.
Fresh Create/Join in M0aSessionController passes configureRecoveryTransport=false. It does not override startup dynamically; the scene's already serialized2 still applies. Recovery startup scopes retain their separate overrides and15s outer deadline.
Current saved scenes (both transport components each): M0aNetworkSpike, M0dBallSpike, M1MovementPrototype, M2BallLoopPrototype, M3RagdollPrototype, M4aMatchLoopPrototype, M4bUtilitiesPrototype, M4cArenaShrinkPrototype, M6aFrontend. All contain1000/2. M0b/M0c share earlier scene infrastructure. No claim about historical author/time beyond present source/docs; Git was not used.
Conclusion:1000ms matches package default;2 is the project's M0c-era recovery configuration, persisted into subsequent scenes, and consequently affects fresh Create/Join too. It is not a default imposed by FPT or MPS, nor only a fake endpoint test setting.

## Proposed controlled experiment — NOT implemented
First compare a real success and MaxConnectionAttempts capture: current allocation endpoint, first inbound UDP, Relay Established, first transport Connect/NGO connected, native reason and packet timing. DTLS cannot be decrypted by this capture; no inferred BIND/accept contents.
If evidence suggests handshake completes near/after the present attempt allowance, propose A/B fresh Create ONLY:1000ms/2 versus1000ms/4 (one variable). Keep recovery scopes15s/2 attempts, disconnect timeout, FPS, region and all other config unchanged. Alternate A/B on the same laptop/FPT, e.g.10 attempts per arm, documenting first launch versus after Leave, failures and durations; no unbounded retries. Not authorized/applied by this report.
Higher success rate would show sensitivity to the establishment allowance, NOT prove the underlying cause is fixed or identify router/network/backend delay. A few successes are not conclusive; original fail evidence remains necessary.

## Verification actually run
PowerShell parser + SIX mocked integration cases PASS: normal idle/current endpoint, active capture blocked, unknown status blocked, pre-existing filters blocked, capture ownership changed (no stop/remove), explicit stale endpoint mismatch flagged. Empty pcapng remains unusable. Fixtures retained in the test's printed TEMP directory; Test-M6aRelayCapture.ps1 can rerun without real PktMon/game.
Actual pktmon start/remove help inspected; live status/filter calls return Access is denied in this agent session, including escalated shell. NO real packet capture or laptop GUI was performed here. User Administrator run is still required. No runtime code/scene change, no game rebuild, no Git/package/Cloud/billing changes.

