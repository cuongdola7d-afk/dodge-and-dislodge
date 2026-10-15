# Laptop native trace: 2026-10-15

Evidence: Logs/M6a-create-investigation-20261015/laptop-native-01 (original log, SHA256 manifest, numbered excerpt). User reports FPT Wi-Fi, no VPN/WARP/routing software. Correct diagnostic build bbf08d370d134f538c829321ad0bc618. This is user GUI evidence, not our scripted test.

Six Create operations: first five reach session completion/Waiting; sixth fails. Session API completion times (not exact visual-ready times) are20.009s,11.188s,11.375s,42.152s,13.197s. Sixth fails after7.914s. Metrics attempts1/3/5/7/9/11 include Leave; network attempts1..6 count connections.

## Confirmed failure timeline (sixth Create)
Times relative to Create at20:14:49.800Z /03:14:49.800 local UTC+7:
- +0.552s Lobby create201.
- +3.123s DA POST200.
- +3.558s membership reconnect200, same Lobby.
- +3.908s first GetLobby returns code present (poll350ms, no inter-poll waits).
- +4.560s Relay join200.
- +5.003s transport start, listening, not connected.
- +7.016s FIRST NGO-disconnected at log9612: nativeReason=MaxConnectionAttempts; RelayEstablished; rx4/375bytes,tx8/2026bytes; no transport Connect, no NGO-connected; shutdownFalse. Latest bounded max-frame sample17.1ms, focusedTrue.
- Next observer line9635 same native reason, shutdownTrue. NGO DisconnectEventHandler calls Shutdown(true) after notifying its subscribers.
- +7.099s handler-start-fault/currentTrue; driver gone.
- SDK Stop request at20:14:56.904 (AFTER disconnect); Lobby DELETE starts+7.116s, returns204 at+7.570s.
- +7.909s game catches NetworkManagerStartFailed; cleanup complete+7.913s.
No game shutdown intent/Cancel initiates this failure. Cleanup follows failed SDK start. The native reason is now observed, not inferred from duration.

## Source interpretation and limits
Installed UTP SimpleConnectionLayer.ProcessConnecting checks connect timeout/attempt counter, then emits MaxConnectionAttempts before disconnecting when the allowance is exhausted. Runtime trace shows connectMS1000/attempts2. These values are serialized in M6aFrontend.unity (both transports); fresh Create passes configureRecoveryTransport=false to its scoped handler, so do NOT claim the recovery wrapper dynamically overwrote this attempt. No parameters changed in this analysis.

This proves the local transport exhausted its connection-establishment attempt allowance. It does not reveal why the transport handshake did not complete in time, nor which packets were lost/delayed or how the DA endpoint processed them. RelayEstablished is not NGO-connected; no BIND failure message here. No evidence establishes FPT as the cause. Packet evidence (paired success/failure) or deeper bounded UTP stage diagnostics would be needed to distinguish handshake/route/service delay. Do not label an arbitrary timeout increase a proven fix.

## Slow metadata is separate
Fourth Create succeeds after42.152s despite15 GetLobby polls:5.894s busy +27.113s polling gaps=33.008s.14 missing-code responses, then code present. Sixth fails even though code is returned on its FIRST poll in350ms. Therefore long metadata wait is not necessary for this handshake failure; this trace does not prove causation between them. Backend publication delay remains unresolved.

No runtime/asset/package change, no new build or same-PC test in this analysis. Original FAILs retained;60FPS/recovery15/countdown3 unchanged. Next useful evidence is a paired packet capture and diagnostic log on the laptop, rather than repeated same-PC testing or a provider change assumed to fix the fault.
