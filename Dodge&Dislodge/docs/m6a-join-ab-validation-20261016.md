# M6a Join A/B — Unity verification 2026-10-16

This supersedes the source-only status in m6a-join-ab-handoff-20261016.md. Current source was compiled with Unity 6000.6.5f1 (NGO 2.13.3, MPS 2.3.3, UTP 6.6.0). The user's Editor was open, so tests/build used the existing isolated `_M3Validation` project with current Assets, Packages and ProjectSettings copied in. No Git operation, package/cache patch, Cloud or billing change. Create latency investigation remains paused; Cloud probe creates only its own rooms as lifecycle setup.

## Changes and findings

- Retained laptop changes: native driver policy verified on SDK startup; cleanup reconciles own membership even when RoomLifetime handled an exception; pending SDK Stop locks new operations until explicit cleanup Retry drains that same task. Retry uses a new handler/session type and calls JoinSessionByCodeAsync, which fetches Relay join allocation through the installed DaHandler. This is not a guarantee that the service's old Relay capacity was released.
- Diagnostic `-dd-join-timeout-ms 4000|12000` retains timeout for the driver lifetime; both arms use fresh attempts 4 and connect 1000ms. No flag means production 4000ms. Recovery driver creation remains 4000ms/2 attempts. No setter rollback on a running driver.
- Diagnostic Ready is locked by frontend, request sender, authority RPC and automatic match start; the member property also locks an updated non-diagnostic authority. Join into an already active match is rejected. Use a Waiting room.
- Unity regression initially FAILED because its fake network handler completed startup without creating a driver, which the new production check correctly rejects. Fixed only that fixture to create/shutdown an actual loopback native driver. Kept first FAIL log; did not weaken native verification.
- Added offline pending-Stop test and extended opt-in Cloud Join probe with injected cleanup failure: new Join must remain locked, explicit cleanup Retry must reconcile the old attempt, and only then can a new Join proceed.

## Executed evidence

Logs in `Logs/M6a-JoinAB-validation-20261016` preserve initial FAIL, corrected offline suite, pending-stop, native API and final compile/asset/regression/build logs.

- BuildVerified: compile, asset checks and M6a/gameplay regressions PASS. Complete Development Windows build, not just replacement EXE.
- Unity Play Mode suite: PASS after fixture correction. M0a lifecycle; M0b state; M0c pause/deadline/late callback/snapshot ACK/takeover; M1–M4c regression. Loopback/virtual Auth fixtures are OFFLINE, not Cloud or GUI acceptance.
- Pending SDK Stop: OFFLINE PASS bounded wait blocks lifecycle; retry drains the original task; next handler isn't stopped by the old completion.
- Native API probe: bound driver remains 4s after setter12s; new driver12s remains12s after setter4s. This is settings behavior, not proof of delayed-packet tolerance.
- `Logs/M6a-JoinTimeout-4000-20261016-081952`: Cloud scripted same PC PASS, both roles. Two successful creates (setup), four successful normal joins including two immediate rejoins; two deliberately failed startup requests; two cancelled in-flight joins. Both diagnostic Ready gates verified.
- `Logs/M6a-JoinTimeout-12000-20261016-082137`: same cases PASS at native12000. Native fresh attempts=4/connect1000 in each arm. Injected failures used loopback:1 to fail connection; they do NOT reproduce natural ProtocolTimeout or AllocationInvalid.
- Final mixed-policy run and delivery hashes: see appended result below.

There is no new two-PC GUI PASS, no laptop Wi-Fi/FPT performance conclusion and no proof that 12s fixes the observed peer6 root cause. No natural ProtocolTimeout/Relay-full reproduced in these runs. Keep production4s. AllocationInvalid/maximum connected players remains a separate service-capacity question; do not reset room, identity or peer, and do not retry indefinitely.

## Laptop commands — each separately

Copy/extract the entire new `Builds/M6aWindows` folder/ZIP, including Data, DLLs and MonoBleedingEdge. Keep this terminal in that extracted folder. Updated Editor: open `Assets/Scenes/M6aFrontend.unity`, Play, create one Waiting room, retain it throughout. Do not press Ready or test Create latency.

```powershell
$exe = (Resolve-Path '.\DodgeDislodge.exe').Path
```

```powershell
$logs = Join-Path $env:USERPROFILE ('Documents\DD-JoinAB-' + (Get-Date -Format yyyyMMdd-HHmmss) + '-' + [guid]::NewGuid().ToString('N').Substring(0,8))
```

```powershell
New-Item -ItemType Directory -Path $logs | Out-Null
```

```powershell
Start-Process -FilePath $exe -ArgumentList @('-dd-profile','m0a_windows','-dd-name','Laptop','-dd-join-timeout-ms','4000','-logFile',('"'+$logs+'\A1-4000.log"')) -Wait
```

```powershell
Start-Process -FilePath $exe -ArgumentList @('-dd-profile','m0a_windows','-dd-name','Laptop','-dd-join-timeout-ms','12000','-logFile',('"'+$logs+'\B1-12000.log"')) -Wait
```

```powershell
Start-Process -FilePath $exe -ArgumentList @('-dd-profile','m0a_windows','-dd-name','Laptop','-dd-join-timeout-ms','12000','-logFile',('"'+$logs+'\B2-12000.log"')) -Wait
```

```powershell
Start-Process -FilePath $exe -ArgumentList @('-dd-profile','m0a_windows','-dd-name','Laptop','-dd-join-timeout-ms','4000','-logFile',('"'+$logs+'\A2-4000.log"')) -Wait
```

```powershell
Select-String -Path "$logs\*.log" -Pattern 'driver-policy-observed|ProtocolTimeout|AllocationInvalid|cleanup-incomplete|cleanup-completed|local-snapshot-ready'
```

Preserve the same Auth profile, network and room code; if an earlier profile differs, use that exact profile throughout. Leave then quit each arm before starting the next. No flag is ordinary gameplay with4s; do not remove the flag while the process is running.

## Short GUI checklist (one screen per PC)

1. Join the Editor's existing code; wait until two player cards/snapshot are ready. Transport Connect or Lobby2/2 alone is not success. Check diagnostic label and disabled Ready on BOTH peers.
2. Leave → immediately Join same code once. Editor must retain the room; one body per player and correct slot.
3. During another Join, press Cancel. It must acknowledge immediately; wait for cleanup; manually Retry once. No late arrival in the cancelled room, no lingering Cleaning after successful drain. If it completes before Cancel, record that case as not exercised.
4. If failure occurs naturally, retain both logs, record exact reason and arm/attempt. Retry once only after cleanup. If Relay capacity remains rejected, stop that case; do not recreate room to hide it.

Acceptance: native log has `driver-policy-observed/matches=True`, `nativeDisconnectMS=4000` or12000, `nativeConnectMS=1000`, `nativeAttempts=4`; successful NGO/snapshot, cleanup then fresh allocation data. Compare A-B-B-A success/failure reasons/time-to-snapshot, not just the total failure count.

## Recovery impact before any production change

The 15s authoritative budget starts at earliest missing peer `SeenAt + LeaseSeconds(2s)`, not necessarily transport disconnect. Local BeginRecovery adopts an existing Reconnecting deadline or starts provisional Now+15s; an epoch's retry does not reset it. Countdown remains3s. A longer native disconnect timeout can delay transport detection/takeover while the shared deadline has already advanced. Before shipping12s, measure physical loss→lease expiry/transport disconnect/takeover, authoritative deadline adoption, snapshot+current epoch ACK and total frozen duration in both roles. No implicit 12+15s promise. Gameplay/60FPS unchanged.

## Final mixed-policy result and delivery

`Logs/M6a-JoinTimeout-12000-mixed-20261016-082356`: PASS on final build. Peer A production/native4000, peer B diagnostic/native12000; each fresh attempts4/connect1000. Ready locked via the diagnostic member property on non-diagnostic peer, both-role Leave/rejoin, failed startup→Retry. Injected cleanup failure prevented new Join; explicit cleanup Retry reconciled membership then next Join succeeded. This is two Windows processes/Cloud SCRIPTED on one PC, not GUI/laptop evidence.

Delivered full player to `Builds/M6aWindows/DodgeDislodge.exe` (366 runtime files verified against validation build). Transfer `Builds/M6aWindows-JoinAB-20261016.zip`; extract the whole M6aWindows folder. Unity's generated backup/debug-symbol folder excluded from shipping archive; existing evidence not deleted. SHA256 of archive: `864c1a84fb2bd26839393cbfa7333c34ab038e478b4afb0682fd22c2d40a9857`. Per-file hashes: `Logs/M6a-JoinAB-validation-20261016/delivered-player-sha256.json`. EXE alone is Unity's unchanged native stub; use Assembly-CSharp.dll/full manifest to identify this source build.
