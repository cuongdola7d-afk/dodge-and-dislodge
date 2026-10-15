# Laptop PlayerX Create FAIL - 15 October 2026

Source G:/PlayerX.log,765959 bytes; retained verbatim with SHA256 manifest in Logs/M6a-create-investigation-20261015/laptop-PlayerX. BuildGUID6de044ce91284829816803b1c51a3ce2 matches the delivered timing build. User actual laptop GUI evidence, not a new scripted test. All UTC timestamps below correspond to local UTC+7 on15 Oct; log's source modification time is01:28:48.

## Four actual Create attempts

| Create | Metrics attempt / network attempt | Seconds | Result |
| --- | --- | ---: | --- |
| 1 | 1 / 1 | 18.280 | NGO connected + local snapshot ready |
| 2 | 3 / 2 | 9.415 | NGO connected + local snapshot ready |
| 3 | 5 / 3 | 8.632 | NGO connected + local snapshot ready |
| 4 | 7 / 4 | 40.460 | NetworkManagerStartFailed |

Metrics counts Leave too; network trace counts connection attempts. Their separate process tags c4c259b7/5441fde3 are independent logger tags, not two processes. Services init1.431s/Auth2.177s occur only in Create1; both are cached in Creates2-4. Earlier Leave cleanups complete before each fresh Create.

## Create4 timeline

| Relative | UTC14 Oct | Local15 Oct | Actual event |
| ---: | --- | --- | --- |
| 0.000s | 18:27:05.444 | 01:27:05.444 | Create; clean state, no session/driver/listening/shutdown |
| 0.651s | 18:27:06.096 | 01:27:06.096 | Lobby Create HTTP201; duration0.644s |
| 1.830s | 18:27:07.275 | 01:27:07.275 | DA Create HTTP200; duration0.299s |
| 2.166s | 18:27:07.610 | 01:27:07.610 | Membership/reconnect HTTP200; code missing, same Lobby |
| 2.167s | 18:27:07.611 | 01:27:07.611 | GetLobby poll begins |
| 36.174s | 18:27:41.618 | 01:27:41.618 | Fifteenth GetLobby returns Relay code; sameLobby=True |
| 36.726s | 18:27:42.170 | 01:27:42.170 | Relay join HTTP200; duration0.551s |
| 37.163s | 18:27:42.607 | 01:27:42.607 | SDK configures DA transport |
| 37.196s | 18:27:42.640 | 01:27:42.640 | Start invoked, listeningTrue, connectedFalse, driver created |
| ~39.217s | 18:27:44.661 | 01:27:44.661 | Failed to connect to server; NGO-disconnected/client0 |
| ~39.219s | 18:27:44.663 | 01:27:44.663 | Transport Disconnect; shutdownTrue |
| ~39.342s | 18:27:44.787 | 01:27:44.787 | Handler start faults, current=True; NGO stopped/no driver |
| 39.371s | 18:27:44.815 | 01:27:44.815 | SDK starts Lobby rollback DELETE |
| 40.148s | 18:27:45.593 | 01:27:45.593 | Lobby cleanup HTTP204; duration0.777s |
| 40.449s | 18:27:45.893 | 01:27:45.893 | Game sees SessionException/NetworkManagerStartFailed; begins local failure cleanup |
| 40.458s | 18:27:45.902 | 01:27:45.902 | Local cleanup completes; no room/driver/NGO |
| 40.460s | 18:27:45.904 | 01:27:45.904 | Public status: Session error(NetworkManagerStartFailed): Failed to start the network manager |

Slow portion: **34.008s** GetLobby polling,15 calls with14 missing-code responses and1 present-code response;6.879s inside calls plus27.128s between calls. All16 observed Lobby reads succeed, no429 or HTTP network errors. DA HTTP is0.299s, so it is not a single40s HTTP request. Polling FINISHED SUCCESSFULLY here; this is NOT the historical315s metadata timeout. The later failure occurs about2.021s after transport start, before ANY transport Connect/NGO-connected/handler-ready/snapshot marker.

## Actual failure source and cleanup

First error, source log line4817: `Failed to connect to server.` Stack: UnityTransport.ProcessEvent, UnityTransport.cs:1147. In installed NGO2.13.3 this is the Disconnect event branch when a client never established its server connection (`m_ServerClientId == default`). It is not proof that StartClient returnedfalse: the trace already shows a native driver and listeningTrue.

SDK stack (same log, following handler-start-fault) reaches `NetworkManagerSession.OnStopCompleted`, line417. This rejects the pending start task with **SessionError.NetworkManagerStartFailed / Failed to start the network manager**, because NGO stopped before the start completion callback. It propagates through NetworkManagerSession.StartAsync -> GameObjectsNetcodeNetworkHandler.StartAsync -> session module initialization.

SDK `SessionManager.InitializeModulesAsync` catches the SessionException and calls `CleanupSessionAsync(session)` -> session.LeaveAsync. This deletes the created Lobby; HTTP204 occurs BEFORE the game's ConnectAsync catch. Then game catch retires its scope, ensures NetworkManager shutdown, logs the failure and releases Busy. This is automatic **failure rollback**, not user Cancel and not the15s in-match recovery timer. Cancel marker count0; no OperationCanceledException. No match/snapshot was attached.

`GameObjectsNetcodeNetworkHandler.StopAsync: Failed to stop session: session was never started` appears twice after startup fault, during SDK rollback and game cleanup. This is secondary: SDK only assigns m_CurrentSession after successful awaited StartAsync; that assignment never occurred. The warnings do not precede or explain the first transport failure. Trace proves native NGO had already stopped by handler-start-fault and remains stopped through final cleanup.

Frontend Connect finally refreshes the Play form when there is no room and the task ends. It does not invoke CancelAndBack/Show(Main) on this failure. Pending/progress ends and the Create/Join form displays the error. The log has no view-navigation marker, so it cannot confirm whether the user's phrase "previous screen" means this form or Main; no spontaneous user-cancel claim is supported.

## Limits and next evidence

There are **ZERO explicit BIND failures or OnTransportFailure markers in this file**. Before Disconnect the driver sent7 packets/1939 bytes and received4/375; Relay status becomesEstablished by Disconnect, but serverTransportId remains0 and NGO-connected remainsFalse. Some UDP traffic reached the driver; that is not a successful DA connection/NGO handshake and does not prove which payloads arrived. No packet capture or native disconnect reason enum was recorded. The~2.021s failure fits existing connectMS1000/attempts2, but the exact underlying native error/reason cannot be asserted from timing alone. Do not label it a BIND no-response error from an older screenshot.

All four Create configuration allocationTags differ (99444627,A9CFDE58,E81D3F38,E75975EB); the fourth starts with no driver, scope currentTrue and callbacks sourceAttempt4. This log provides no evidence for reused old allocation or a stale-room callback as the failure trigger. It also cannot exclude a service/DA handoff/network-path problem. The causal relation between slow metadata publication and later startup failure is unproven.

An unrelated Curl error7 to config.uca.cloud.unity3d.com occurs near initial startup; three Creates then succeed. It is not the logged failure for Create4 and is insufficient to identify its cause.

Keep the current build and connection limits. To identify the lower-level failure, capture a SUCCESS and FAIL of laptop Create (not just Join), with action UTC times and the existing bounded transport trace/packet capture; record Wi-Fi/hotspot for each. A paired Editor log is useful only if Editor participated in the same room. No runtime change or build was necessary for this analysis; original recovery15s/countdown3s/60FPS remain.


## Follow-up: native Disconnect origin and diagnostic build (2026-10-15)

Source-level chain, tied to the preserved FAIL stack (not a new laptop reproduction):
1. `UnityTransport.ProcessEvent` pops native Disconnect. The first error at PlayerX line4817 is emitted here when the client has no server transport connection. It reads the native reason byte and calls `SetDisconnectEvent` BEFORE notifying NGO.
2. Installed `NetworkConnectionManager.DisconnectEventHandler` generates disconnect information, invokes the client-disconnected callbacks, then calls `NetworkManager.Shutdown(true)` if shutdown is not already in progress. This explains the old trace's shutdownFalse in NGO-disconnected followed by shutdownTrue in the transport observer (which is subscribed after NGO). The observed order is not evidence of the game calling shutdown first.
3. NGO stops; MPS `NetworkManagerSession.OnStopCompleted` rejects its unfinished start. SDK Lobby rollback follows, then the game's failure cleanup. Neither the cleanup warnings nor the UI return initiated the native Disconnect.

The old log does NOT record the native Disconnect reason byte/enum, so MaxConnectionAttempts, remote close, protocol/authentication failure cannot be distinguished from the ~2.021s interval alone. RelayEstablished is only the Relay binding stage; no transport Connect or NGO-connected was logged. No runtime timeout/retry/lifecycle fix is justified yet.

Targeted diagnostics now capture `nativeReason` from the installed public NetworkTransport API in BOTH NGO-disconnected (before shutdown) and transport-Disconnect (from the captured source transport). The trace includes per-attempt transportConnectSeen/ngoConnectedSeen, source attempt/current, SDK Stop request, game cleanup stop intent, fallback shutdown and recovery-terminal shutdown intent. Only non-Data transport events are observed (cap32/attempt); no payload, custom remote disconnect text, token or key is logged. `ngoReasonPresent` states whether NGO has a reason without printing untrusted server text. A later TransportShutdown event must not replace interpretation of the FIRST Disconnect reason. Existing UTC/monotonic times, six startup samples and scoped HTTP summaries remain.

The separate34.008s Relay-code polling investigation is unchanged: all relevant HTTP calls succeeded; the client repeatedly observed absent metadata before a present-code response. The SDK's polling schedule accounts for27.128s between calls. Client logs cannot distinguish slow backend allocation/publication from read visibility latency, and do not prove it caused the later native Disconnect. Do not merge this with the historical315s poll expiry.

Laptop retest: copy the ENTIRE rebuilt M6aWindows folder. Start with a unique `-logFile` path; record one successful Create and, if it recurs, one failed Create, with Wi-Fi/hotspot and action time. Preserve the full log. Compare the FIRST nativeReason and any earlier game-shutdown-intent/SDK-handler-stop-request, then transport Connect, NGO connected, snapshot. No timeout increases or unlimited retries were added. This diagnostic build is not a claim that the laptop fault is fixed.


### Verification of the diagnostic build
- Full BuildVerified compile, asset validation and bundled offline regression checks: PASS (`Logs/M6a-create-investigation-20261015/build-native-disconnect.log`).
- One scripted Cloud matrix on this PC: Editor + Windows, two rooms, one immediate rejoin per direction, creator role swap/new room, one intentionally invalid loopback Relay endpoint then Retry. Both processes exited0. Evidence: `Logs/M6a-performance/regression-rejoin-native-reason-20261015` (full logs, a.txt/b.txt, native-reason-excerpt.txt).
- Controlled failure FIRST callback at19:55:25.4068762Z: `nativeReason=MaxConnectionAttempts`, both handshake flagsFalse, shutdownFalse; subsequent transport observer same reason, shutdownTrue. SDK stop/game cleanup are later. Retry and snapshot succeeded. This validates diagnostic ordering; the injected endpoint has RelayNotEstablished/rx0, unlike laptop PlayerX RelayEstablished/rx4. It does NOT identify the laptop's unknown native reason.
- Delivered full367-file build,206689041bytes; every file hash verified. BuildGUID `bbf08d370d134f538c829321ad0bc618`. Receipt: `Logs/M6a-create-investigation-20261015/native-disconnect-delivery.json`. Source/package parity with validation clone checked.
- No physical GUI/laptop/two-machine reproduction in this follow-up. No claim of fixing the original Create failure. No connection limits, 60FPS, recovery15s or countdown3s changed. Original PlayerX-FAIL.log remains preserved.
