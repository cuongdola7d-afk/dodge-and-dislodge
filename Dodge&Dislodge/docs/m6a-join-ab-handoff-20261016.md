# Join/rejoin A/B handoff — 2026-10-16

## Current status — investigation paused by user

Join investigation and A/B testing are paused. Do not execute the historical build/test instructions below, request repeat tests, change timeouts or start another phase until the user explicitly requests it. Create-latency investigation remains paused too. Preserve current configuration, Cancel/cleanup fixes, original logs, correlation IDs and Unity support material.

Accepted GUI evidence: 21 successful Join/Leave/rejoin cycles at the existing 4-second timeout: A1=5, B1=6, B2=5, A2=5. Each player log records SynchronizeComplete, local-snapshot-ready and completed Leave. A1 additionally records one SessionNotFound, confirmed by the user as a mistyped code; exclude it from failures with a correct code. No ProtocolTimeout or AllocationInvalid appears in these four player logs. This records successful real GUI use, not proof that the intermittent fault is completely eliminated.

Evidence qualification: all four players used build GUID edf6927fc39b48a4a3bc3ee0eb102ea4 and logged disconnectMS=4000, including files named B1/B2-12000. Those player logs lack nativeDisconnectMS and driver-policy-observed; the Editor log contains the new markers. Thus this is accepted as the existing 4s configuration result, not a native-verified 4s-versus-12s comparison or runtime validation of the latest source changes. Input files: E:/EditorR.log, E:/A1-4000.log, E:/B1-12000.log, E:/B2-12000.log, E:/A2-4000.log. Original files remain untouched.

Unresolved, parked: intermittent pre-synchronization ProtocolTimeout root cause; Relay slot retention/AllocationInvalid and lack of confirmed remote slot-release API; runtime validation of latest cleanup and late-callback guards; player/Editor build provenance mismatch; any benefit or gameplay/recovery impact of 12s. No production timeout change is justified by this sample. Do not infer that previous Cancel PASS validates all subsequent cleanup edits.

Normal play source review: without `-dd-join-timeout-ms`, Enabled is false, default timeout is 4000ms and the local member advertises dd_join_diagnostic=0. Ready/Playing is not blocked by this diagnostic when all room members are in normal mode; ordinary readiness rules still apply. The build method does not force diagnostic mode. Launch the normal executable without that flag (even `-dd-join-timeout-ms 4000` explicitly enables the diagnostic lock). A diagnostic peer intentionally locks the whole room; restart that peer without the flag and leave its old diagnostic membership before normal play. Do not remove this safeguard or change a running driver's setter to claim a rollback. No runtime source edit was necessary for normal-mode unlocking.

This pause update changes documentation only. No Unity compile, regression, build or further GUI test was run by the agent. No new executable was produced.

## Historical handoff — inactive while paused

Original handoff status: source changes only on laptop without Unity. No compile, Unity regression, Cloud run, GUI two-PC PASS or Windows build performed by the agent. The executable used in the subsequent GUI run predates these source changes.

Laptop verification performed: `python scripts/Test-JoinABSource.py` passed 10 source-contract assertions; PowerShell AST parser accepted both command blocks below. These are textual/static checks, not C# type checking or behavioral tests. Manual source review covered Cancel before/after SDK start, attached/unattached failure cleanup, guest Leave, pending Stop and generation-retired callbacks. Runtime races remain to be verified on Unity.

Existing opt-in `-dd-join-timeout-ms 4000|12000` policy is retained. No flag means production 4000 ms. Both diagnostic arms force fresh attempts=4, connect=1000 ms; Ready and match start are locked locally and through member property. Use an updated Editor authority too. Recovery-created drivers retain 4000 ms / 2 attempts. No setter rollback on a live driver.

This change verifies native CurrentSettings after SDK Start invocation and completion, emits `driver-policy-observed/matches=True` together with `nativeDisconnectMS`, `nativeConnectMS`, `nativeAttempts`. Mismatch rejects after draining Start. If the SDK creates a transport that missed pre-start configuration, this fails closed rather than claiming the setter changed that driver. Runtime confirmation is still required.

Cleanup now reconciles own membership even after an attached room exit (RoomLifetime can swallow backend errors), attempts the existing graceful disconnect before failed-Join cleanup, and labels incomplete cleanup accurately. Guest Leave also confirms own membership removal. SDK Stop exceeding its existing bounded wait keeps Join locked; Retry cleanup drains the same task. Cancel's generation/retirement/tracked SDK request flow is preserved. AllocationInvalid is latched from trace observations as well as NGO disconnect; UI states remote capacity release is unconfirmed. Manual retry uses a new scoped handler, unique SDK session type and JoinSessionByCodeAsync to request current connection/allocation data. It does not guarantee a new remote allocation or release of a retained Relay slot. No API to evict a stale remote binding is added; no room reset, peer removal, identity switch, arbitrary delay or automatic infinite retry.

## PC with Unity: required, not executed here

Use installed Unity 6000.6.5f1 and the existing pinned packages. Close this project's Editor before batch mode. From repository root, run each PowerShell command separately:

```powershell
$project = (Resolve-Path '.\Dodge&Dislodge').Path
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
if (!(Test-Path -LiteralPath $unity)) { throw 'Use the existing Unity installation path; do not install automatically.' }
New-Item -ItemType Directory -Force -Path "$project\Logs\JoinAB" | Out-Null
$run = Start-Process -FilePath $unity -ArgumentList @('-batchmode','-quit','-projectPath',('"'+$project+'"'),'-executeMethod','DodgeDislodge.Editor.M6aProjectTools.BuildVerified','-logFile',('"'+$project+'\Logs\JoinAB\build.log"')) -Wait -PassThru
if ($run.ExitCode -ne 0 -or !(Select-String -LiteralPath "$project\Logs\JoinAB\build.log" -SimpleMatch '[M6a] Windows build PASS' -Quiet)) { throw 'Build/checks failed; do not distribute the old executable.' }
Compress-Archive -Path "$project\Builds\M6aWindows\*" -DestinationPath "$project\Builds\M6aWindows-JoinAB.zip" -Force
Get-FileHash -Algorithm SHA256 -LiteralPath "$project\Builds\M6aWindows-JoinAB.zip"
```

BuildVerified runs its existing checks and builds the complete player folder. Review compile/check/build log; also run existing Cancel and rejoin probes on Unity, including injected cleanup failure, late completion and SDK-stop pending. These are scripted checks, not two-PC GUI acceptance. Transfer/extract the entire ZIP on laptop (exe, Data, DLLs and all other files). Do not copy only the executable. Preserve old build separately.

## Laptop: only after receiving the new full build

Open the updated Editor scene on PC; use its already-created Waiting room. Do not test Create latency. Leave before closing each laptop arm; use the same Authentication profile and code in all arms. Set `$exe` to the extracted NEW folder. The profile below is the existing default Windows profile; if previous runs used another profile, keep that exact profile throughout.

```powershell
$exe = 'D:\M6aWindows-JoinAB\DodgeDislodge.exe'
$logs = Join-Path $env:USERPROFILE 'Documents\DD-JoinAB'
New-Item -ItemType Directory -Force -Path $logs | Out-Null
Start-Process -FilePath $exe -ArgumentList @('-dd-profile','m0a_windows','-dd-name','Laptop','-dd-join-timeout-ms','4000','-logFile',('"'+$logs+'\A1-4000.log"')) -Wait
Start-Process -FilePath $exe -ArgumentList @('-dd-profile','m0a_windows','-dd-name','Laptop','-dd-join-timeout-ms','12000','-logFile',('"'+$logs+'\B1-12000.log"')) -Wait
Start-Process -FilePath $exe -ArgumentList @('-dd-profile','m0a_windows','-dd-name','Laptop','-dd-join-timeout-ms','12000','-logFile',('"'+$logs+'\B2-12000.log"')) -Wait
Start-Process -FilePath $exe -ArgumentList @('-dd-profile','m0a_windows','-dd-name','Laptop','-dd-join-timeout-ms','4000','-logFile',('"'+$logs+'\A2-4000.log"')) -Wait
Select-String -Path "$logs\*.log" -Pattern 'driver-policy-observed|nativeDisconnectMS|AllocationInvalid|ProtocolTimeout|cleanup-incomplete|cleanup-completed|local-snapshot-ready'
```

Run one command at a time. Per arm: Join the Editor code; wait for authoritative snapshot/player readiness (transport Connect alone is not success); verify diagnostic label and Ready lock on both peers; Leave then rejoin once; Cancel one in-flight Join then wait for cleanup and manually Retry once. If timeout/AllocationInvalid occurs naturally, retain both logs, verify cleanup completion before one manual retry. Stop that case if capacity rejection persists; do not recreate the room to hide it. Inject timeout/cleanup-failure/late callbacks with the existing Unity probes on PC if not naturally observed. Maximum four arms, no unbounded retries. Keep FAIL results.

Record process/attempt, build GUID, session/correlation IDs, native policy, transport Connect, NGO Synchronize/Complete, snapshot ready, failure reason, cleanup completion, Retry result. Confirm no extra player objects and Editor peer remains connected. Compare A-B-B-A failures and time to snapshot. This measures tolerance/stability, not root cause. Do not call same-machine scripted evidence two-PC GUI PASS.

## Recovery and release decision

Keep production 4s pending results. If 12s improves admission, retain it as lobby-only diagnostic until gameplay impact is measured or Unity supplies a supported scoped native-timeout mechanism. A whole-room 12s production policy requires explicit acceptance; no setter-based 12→4 claim.

Authoritative M0cRecoveryRules.Tick starts the 15s budget at the earliest missing peer's SeenAt + LeaseSeconds (2s), not necessarily the transport disconnect callback. Local BeginRecovery reuses an already observed Reconnecting deadline, otherwise starts a provisional Now + 15s. A new interruption during ResumeCountdown starts a new epoch/budget. Retry within an epoch must not restart the deadline. Countdown remains 3s; frame target remains 60.

Before any production timeout change, measure physical network loss→lease expiry, loss→transport disconnect, loss→authority takeover, shared/local deadline adoption, remaining recovery time at reconnect, snapshot/pose/current-epoch ACK, resume countdown, and total frozen duration for both roles. Include brief loss, prolonged loss, both absent and late recovery. A longer native timeout may delay takeover while the shared lease deadline has already advanced; do not assume wall-clock budget is simply 12+15.

Create investigation remains paused. Existing logs/correlation IDs and Reports/UnitySupport-20261016 are preserved. Unity's discussion describes Relay-code delivery through Lobby, with MPS 2.3.3/33s and IN-155108 reports; this is related reference evidence, not proof of this Join failure's root cause: https://discussions.unity.com/t/lobby-creation-randomly-fails-due-to-no-join-code-returned-from-lobby/1721811


## Unity verification follow-up — 2026-10-16

See [Join A/B Unity validation and laptop commands](m6a-join-ab-validation-20261016.md). Source-only handoff status above describes the laptop stage; executed Unity/build evidence is recorded separately. Create latency remains paused.
