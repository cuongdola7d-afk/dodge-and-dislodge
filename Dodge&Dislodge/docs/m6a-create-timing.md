# M6a Create Room timing investigation - 15 October 2026

## Confirmed findings

The historical 319.280s failure was inside **SDK `WrappedDistributedAuthorityService.PollLobbyForJoinCodeAsync`**, not NGO startup, Relay BIND, rendering, or a game sleep. The preserved stack reaches `WrappedDistributedAuthorityService.cs:200`, the explicit throw when no Relay join code is found after polling. `DaHandler.CreateAndJoinSessionAsync` wraps it as `SessionException(Unknown): Failed to create and join session`.

Installed MPS is still 2.3.3. `IDistributedAuthorityService.DefaultTimeout` is **315 seconds**, not the 300s stated in the earlier performance audit. Source order: Create Lobby -> session modules/Lobby subscription -> DA `CreateSessionForLobbyIdAsync` -> `JoinSessionForLobbyIdAsync` -> Lobby membership/reconnect -> GetLobby polling -> Relay JoinAllocation -> network configuration -> transport -> NGO connection -> session API returns -> snapshot readiness. Explicit region remains asia-southeast1, so the SDK QoS region-selection branch is not taken.

The historical trace, process1ba2cae1/attempt6:

| UTC on 14 Oct | Real-time seconds | Event |
| --- | ---: | --- |
| 16:05:44.328 | 64.939 | Create starts with no driver/listening/shutdown/session |
| 16:11:03.608 | 384.219 | Failed; stack contains PollLobbyForJoinCodeAsync line200 |
| 16:11:03.610 | 384.221 | Game local cleanup finishes; no driver/NGO |

There was **no SDK-configuration, transport start or NGO connection** in that attempt. The source stack identifies the wait more precisely than total time alone. The SDK had returned from its DA Create API to reach the polling throw. Historical per-HTTP duration/status, poll count, exact internal start time and backend reason were not logged; do not reconstruct them from319s. Local cleanup is recorded; service-side membership cleanup for this historical FAIL was not independently queried. Original FAIL stays in `Logs/M6a-performance/regression-rejoin-ack/Editor.log`; compact excerpt and original SHA256 are in `Logs/M6a-create-investigation-20261015`.

## New measurements actually executed

One desktop, Ryzen5600X/RTX5060, Unity6000.6.5f1, MPS2.3.3/NGO2.13.3/UTP6.6.0; Windows development player1280x720, hidden/batch scripted UI. Editor validation process is batch/headless. These are real Auth/Lobby/DA/Relay/NGO calls, **not laptop/two-machine GUI performance evidence**.

| Create case | SDK trace attempt | Result / seconds to local snapshot or cancelled cleanup |
| --- | ---: | --- |
| First after Windows launch | 1 | PASS40.023s |
| After Leave | 3 | PASS6.549s |
| Cancel while actual DA HTTP is pending | 5 | Cancelled/drained4.685s total |
| New Create after Cancel | 6 | PASS6.433s |
| Editor creator, separate two-peer matrix | 1 | PASS9.201s |
| Windows creator after Leave/role flip | 5 | PASS6.763s |
| Editor Create, Ready/frontend matrix | 1 | PASS9.059s |

Seven actual Create attempts in these runs: **six successful, one cancelled**. No fresh319s FAIL was reproduced; the original remains FAIL. Metric attempt IDs also increment for Leave, so they need not be consecutive Creates.

For the40.023s first Create (processf492085d): initialization0.466s; Authentication0.632s; initial Lobby create HTTP0.493s/status201 (labelled Lobby-HTTP/other in the first observer build; corrected to /create in final build); DA Create HTTP0.472s/status200; DA membership check0.317s. GetLobby polling began at+3.540s and returned a join code at+36.675s. **15 poll calls:6.011s inside calls plus27.122s between calls**, about33.133s combined. Initial samples have code absent; the fifteenth has code present. Relay JoinAllocation HTTP0.611s/status200; NGO connected at+39.268s; local snapshot at+40.023s. The poll gaps match installed SDK retry scheduling (initial~1s, subsequent~2s). `ConnectAsync` simply awaits the SDK during this interval; there is no game retry/backoff/sleep here. HTTP and API wrappers overlap; **do not add their totals together**.

The cancelled Create encountered one HTTP429/GetLobby rate-limit rejection (code16429), which the installed SDK retry condition handled; the next poll succeeded. This is evidence for that attempt only, **not evidence that rate limiting caused the historical319s FAIL or40s successful Create**. Cancel was at+1.050s while DA HTTP was actually pending; SDK finished provisioning, the retired scope rejected configuration before transport start, SDK deleted the Lobby (HTTP cleanup ACK), and game cleanup ended at+4.685s. An independent GetJoinedSessionIds query returned0; no late room attached; the next Create worked. Cancel-to-local-cleanup was about3.635s, or3.899s through independent membership verification. We did NOT test Cancel during a315s backend stall.

## Unknowns and interpretation

Confirmed: the variability is dominated by **waiting for Relay metadata through the SDK's Lobby polling/backoff**, not60FPS/render limits or a game-imposed delay. A200 DA Create response means accepted request, not completed provisioning. Why the join code remained unavailable for the historical failure is unresolved: service-side provisioning/publication and SDK/service metadata handling need a fresh failing trace (and potentially Unity service diagnostics). This client evidence cannot distinguish the backend cause. No speculative networking fix, timeout increase, extra retry, early allocation or authentication prewarming was applied.

Create cancellation in this installed SDK has no public CancellationToken. The current implementation now acknowledges the click immediately, retires the attempt generation/scope, and leaves the original SDK task running as one tracked drain. The Play screen explicitly says Unity MPS is still provisioning/cleaning and keeps Create/Join locked. It returns to Main only after the task and cleanup finish. A cleanup failure remains terminally locked with an explicit **RETRY CLEANUP** action. This is immediate UI cancellation, not an HTTP abort; a 315s SDK poll can still take its existing budget in the background.

For a cancelled Create that returns a late session handle, the game deletes the creator-owned session rather than merely leaving it. The scoped SDK observer also retains the exact lobby ID in memory (never logs it), allowing cleanup of that attempt if MPS returns no handle after Relay-code polling. Generation/scope guards still prevent late configuration, NGO start, room attachment, or navigation. No new Create/Join can overlap the drain or an unconfirmed cleanup failure.

## Instrumentation and safety

`M6aConnectionMetrics` uses Stopwatch monotonic time plus UTC/process/attempt IDs. Steps include actual recovery-retirement cleanup, cached or new Services initialization, cached or new Auth, Session API, DA/Relay configuration, transport connect/start, local NGO connect, handler-ready, Session API return, local snapshot, Cancel and failed cleanup. Connection timing is on by default in M6a; `-dd-connect-trace 0` disables it unless FPS measurement is enabled. FPS measurement still uses F8 / `-dd-perf 1`.

`M6aSdkTiming` is an optional scoped observer of **installed** internal APIs, using DispatchProxy on the current Mono Windows target. It forwards exactly the original arguments, timeouts, tasks' results and exceptions; it does not issue a second request or change SDK retry policy. It observes original Lobby/DA/Relay HTTP calls, DA Create API and DA membership/poll calls. It restores original fields after SDK completion and cleanup, including Cancel. Schema failure logs observer-unavailable and leaves Create functional, rather than manufacturing timings. The captured attempt never labels a later room. Reflective types are preserved in link.xml. This observer is not advertised as an IL2CPP solution.

HTTP trace emits only allowlisted operation labels, status codes, configured timeout, duration and gaps. Poll result emits only code-presence/same-Lobby booleans. No URLs, codes, Lobby/Auth IDs, keys, tokens, request/response bodies or headers are logged by the observer. First three calls, every16th, slow/error responses and final summaries are sampled, with bounded lines per attempt. No per-frame polling/log formatting. Summaries retain counts, HTTP successes/429/network errors and missing/present metadata. Lobby HTTP timeout10s and DA HTTP timeout100s observed in final build are **existing SDK settings**, not changes. Distinguish nested API/HTTP scopes from independent waits.

## Checks and delivery

- `build-final.log`: compile, M6a/M4c assets and offline M0c/M4a/M4b/M4c regression checks PASS. Observer checks verify internal interface proxy generation, original result/exception identity, metadata presence and no URL/query/exception-message serialization. Offline checks do not establish Cloud reliability.
- `cloud-create-sequence`: three Creates and one Cancel as above; GetJoinedSessionIds count0 after every Leave/Cancel; no late room/driver revival, next Create PASS. Real Cloud, one PC, scripted frontend events, **no physical GUI clicks**. This first measurement build predates only final diagnostic labels/counters/cached-init markers; game/SDK operations are identical.
- `regression-rejoin-create-observer-20261015`: both processes exit0; final build, both creator/guest roles, two immediate rejoins, new-room handoff, one loopback-startup failure -> exact cleanup -> Retry PASS. The injected failure is not real network loss.
- `regression-frontend-create-observer-ready-20261015`: both processes exit0; final build, Create/Join/cards/Leave/rejoin/both Ready -> existing3s countdown -> Playing/forfeit PASS. Cancel explicitly skipped here; it was tested separately above.
- No new actual outage/kill/recovery GUI test on laptop. Prior recovery15s/countdown3s and60FPS behavior retained; no gameplay/networking policy changed.

Full build `Builds/M6aWindows/DodgeDislodge.exe`, buildGUID6de044ce91284829816803b1c51a3ce2. Full output hashes, source/package parity and assembly SHA256 in `Logs/M6a-create-investigation-20261015/delivery-receipt.json`. Original FAIL logs/evidence preserved. No Git/package/Cloud/billing operation.

User report15 Oct: laptop GPU~98% ->~80%, feels less hot; Leave/rejoin GUI works on Wi-Fi and hotspot. This is user manual evidence, not an agent-measured temperature or HD620 performance certification.

## Short laptop GUI capture

Copy the entire rebuilt M6aWindows folder to laptop. From that folder, PowerShell:

```powershell
.\DodgeDislodge.exe -dd-profile m0a_windows -dd-name PlayerB -logFile "$env:USERPROFILE\Desktop\M6a-create-laptop.log"
```

Connection trace is already enabled; optionally add `-dd-perf 1` to also sample bounded FPS measurements. Keep existing profiles separate from Editor. Create traces do not require packet capture or administrator permissions.

1. After fresh launch, PLAY/Create once; note local time, screen result and whether snapshot/Lobby completed.
2. Leave/confirm, then Create again when enabled. Do not restart the app.
3. If Create is slow, Cancel once while pending. Wait for the cleanup status to finish; do not kill the process. Then Create again. Confirm no old-room navigation/cards and next room round0/Waiting.
4. Let one slow Create finish/fail without Cancel; keep the whole log including failure/cleanup/next attempt. Also retain Editor log if it was part of the two-machine test. If a log already exists, use a new filename before launching; never overwrite a FAIL.

Record first/after-Leave/after-Cancel for3-5 bounded attempts, not automatic spam. In a FAIL, the useful last marker is DA HTTP begin/end versus DA-membership-poll/GetLobby/codePresent versus Relay HTTP/configuration/NGO. Do not infer that Lobby membership means connected. The315s Create provisioning budget is separate from the unchanged15s in-match reconnect deadline. Fresh failing laptop evidence is still needed to identify backend/service cause.

## Cancel lifecycle update - 15 October 2026

Runtime/API inspection reconfirmed MPS2.3.3 `CreateSessionAsync`, `JoinSessionByCodeAsync`, DA HTTP and Relay-code polling expose no per-operation cancellation token; the installed DA default remains315s. The game therefore cannot safely abort that SDK call. `CancelUiConnectAsync` no longer awaits it on the UI path. It records Cancel, increments the connection generation, retires the scoped handler, returns immediately, and keeps the original task as the sole owner of late cleanup. The frontend shows `CANCELLING / CLEANING...`; Create/Join and repeat Cancel stay disabled until safe. Cleanup failure shows `RETRY CLEANUP` and remains locked.

`Logs/M6aCancelCloud-final-20261015` is a real Cloud, one-PC, scripted frontend run of the final code: first Create and Create-after-Leave passed; Cancel during actual DA HTTP was acknowledged in **1ms**; the late Create handle was deleted (Lobby cleanup HTTP204), local NGO stayed stopped, and `GetJoinedSessionIdsAsync` returned0. A second Cancel injected one bounded cleanup exception: the UI stayed locked and exposed Retry cleanup; Retry removed the exact resource, membership returned0, and the following Create passed. Total: five Create attempts, three successful and two cancelled/drained. This proves the lifecycle/guards with real Cloud calls but is not physical GUI, laptop, two-machine, or a naturally occurring cleanup failure.

`Logs/M6aCancelCloud-trace-off-20261015` reruns the same five-attempt matrix from the delivered executable with connection trace disabled. It also passes, proving the in-memory exact-lobby cleanup remains active independently of metric output.

Official session/network flow reference: https://docs.unity.com/en-us/mps-sdk/create-session and https://docs.unity.com/en-us/mps-sdk/session-networking. Exact315s timeout/retry and call ordering above are from installed2.3.3 source, not assumed from current online SDK docs.


## User laptop PlayerX follow-up -15 October2026

Actual GUI Creates18.280s,9.415s,8.632s succeeded; fourth40.460s FAIL. Fourth poll finished successfully at36.174s, then transport/DA connection failed before NGO connected, with NetworkManagerStartFailed. SDK failure rollback deleted Lobby(HTTP204), then game cleanup; no Cancel marker. This differs from the historical315s polling timeout. No BIND failure is logged; underlying native connection reason still unknown. Full timing/stack and retained FAIL: [m6a-create-playerx-analysis.md](m6a-create-playerx-analysis.md). No runtime/package/timeout change.


15 October laptop solution GUI: [precise Join failure analysis](m6a-laptop-solution-analysis.md). Fresh driver4 confirmed; failures ProtocolTimeout then Relay capacity rejection, not MaxConnectionAttempts. Cancel cleanup1.937s. No configuration change.

Matched F:/Editor.log recovered without rerun: peer6 received DA ConnectionApproved and began Synchronize but never completed; owner stayed connected. See the paired Editor section in m6a-laptop-solution-analysis.md; cross-machine clock ordering remains uncalibrated.


16 October source audit: [peer6 timeout, Synchronize and cleanup ownership](m6a-peer6-source-audit.md). ProtocolTimeout is UTP valid-receive inactivity, not scene timeout. Existing logs do not prove a game cleanup bug; no runtime/timer change or rerun.


16 October: [timeout separation implementation options and bounded A/B specification](m6a-timeout-separation-plan.md). Offline bound-driver probe confirms setter does not update live timeout. Production unchanged. Two sanitized Unity support drafts/timelines packaged at Reports/UnitySupport-20261016.zip, not sent.


## Unity verification follow-up — 2026-10-16

See [Join A/B Unity validation and laptop commands](m6a-join-ab-validation-20261016.md). Source-only handoff status above describes the laptop stage; executed Unity/build evidence is recorded separately. Create latency remains paused.
