# M6a GUI laptop Leave/rejoin FAIL -14 October2026

Latest status update,14 October2026: user subsequently reports normal Editor+laptop GUI Create/Join/Leave after switching both sides between Wi-Fi and phone hotspot. User suspects previous room-not-found errors were wrong-code entry. This is manual user-reported success; exact old transport root causes are not proven or rewritten. FAIL logs and captures below remain historical evidence. See docs/m6a-testing.md, Latest user manual GUI confirmation. No new capture/retest is required solely to confirm the already reported successful operations; diagnostic steps below remain available if the failure recurs.

User-confirmed arrangement: Editor PC creates room; Windows laptop joins/leaves/rejoins; both on the SAME Wi-Fi. Screen error: NetworkManagerStartFailed. These are user GUI results, not agent-generated input.

## Preserved evidence / exact scope

Sources `F:/Player2.log` (737236 bytes) and `F:/Editor.log` (3137090 bytes) remain untouched. SHA256, byte sizes, current-episode counts and redacted FAIL copies are in `Logs/M6a-laptop-rejoin-20261014`. Editor.log contains several older M4c plays from13 October: comparison here uses ONLY the M6a episode beginning at line30476, process5c4348c5, UTC14 October09:25. Laptop process46957200.

Laptop buildGUID `fe150419dcdc4a289f582d6323b2c08e` matches the delivered rejoin-fix smoke log. New trace fields and graceful3-pass marker are present. This is evidence of the delivered build and execution of the flush, not a SHA256 verification of every file copied onto the laptop.

## Paired timeline (UTC14 October; local VN time is UTC+7)

Both logs share room `T8YjirZ6Dmi4f7eUUpENRP` and Relay35.247.136.235:37001. Anonymous IDs differ; display names/client IDs are not used as identity evidence.

| UTC | Proven event |
| --- | --- |
| 09:25:30.141 | Editor Create starts. |
| 09:25:36.291 /37.855 /38.612 | Editor SDK DA config /NGO connected as client1 /session API completes. |
| 09:26:11.299 /21.137 | Laptop initial Join /SDK config, allocation tag79060CE2. Service-to-config9.837s is initial Join overhead, not an active-match15s recovery. |
| 09:26:21.316 /22.541 /22.997 | Laptop native driver starts /Relay transport connected /NGO connected as client2. |
| 09:26:23.265 /23.863 | Editor observes client2 /laptop session API completes. Both readiness traces reach2. |
| 09:26:29.917 /29.934 | Laptop intentional Leave /graceful3-pass protocol drain completed. |
| 09:26:30.849 | Leave cleanup: handle disconnected/memberfalse, networkstopped, NGO stopped, original UTP restored, no driver/cleared allocation. |
| 09:26:42.270 /45.916 /45.933 | Rejoin attempt2 /NEW tagAE7CBA66 /new DA driver starts. |
| 09:26:47.947-.948 | Explicit `server didn't answer any BIND message`, disconnect after2.015s, relayStatus AllocationInvalid. NO transport Connect or NGO-connected in this attempt. |
| 09:26:48.037 /49.599 /49.954 | Handler-start fault /SDK NetworkManagerStartFailed /membership reconciliation and local cleanup finish. |
| 09:26:59.026 /09:27:02.078 /04.083 | Retry3 /native start with NEW tag5D82853C /disconnect after2.005s, relayStatus NotEstablished. Only generic Failed to connect, not a second explicit BIND line. |
| 09:27:08.611 | Retry3 cleanup finishes. |
| 09:27:37.533 /42.847 /44.862 | Retry4 /native start with NEW tagA5463E38 /disconnect after2.016s, NotEstablished. Again no transport Connect/NGO connection. |
| 09:27:46.558 | Retry4 cleanup finishes. |

Cleanup-to-next-attempt-begin is11.421s in the logged rejoin. Attempt-begin is after AuthenticateAsync; the old frontend does not log a UTC click timestamp, so this is NOT proof the user delayed clicking11s. It does show the service/driver Join begins long after the flush, and does not reproduce the previous same-frame capacity rejection.

Editor stays in its room. Its current episode has one successful remote NGO-connected/client2 trace. After Leave its readiness drops from2 to1; each failed rejoin creates `LobbyOnly` membership then removes it, while NGO/ready stay1. These roster lines lack UTC, so exact seconds cannot be assigned to each. There is no later client2 NGO connection in the Editor episode. Room membership2/2 never proves the failing laptop connected.

Counts in supplied LAPTOP log: explicit BIND no-response1, capacity rejection0, SessionConflict0, send-queue-full0, recovery attempts0. Each failed attempt has a matching sourceAttempt for its own transport callback, current=True, fresh configuration and completed reconciliation/local stop. No old callback stopping a newer driver is demonstrated.

## Compared with scripted PASS

Previous same-PC M4c/M6a rejoin matrices reached Relay Established -> transport Connect -> NGO connected -> current room snapshot/ready2 on every successful rejoin. The earlier BEFORE-fix failure instead received an explicit Relay capacity rejection, followed by AllocationInvalid, about1.1s after configuration. The laptop failure is at/before successful binding, about2.0s after native startup, with no capacity rejection, despite running the graceful flush. It is a distinct observed failure. The same screen SessionError code wraps both failures and does not identify their common cause.

The user GUI result is FAIL. Earlier24 rejoin passes are genuine same-PC Cloud SCRIPTED evidence; they must not be promoted to two-PC/Wi-Fi GUI success. The first supplied GUI Join does establish that this laptop/build/network reached NGO and snapshot at least once.

## Installed-source audit / limits

NGO StartClient succeeded sufficiently for a native driver/listening client to exist. Error is propagated later after transport disconnect, through MPS NetworkManagerSession.OnStopCompleted as NetworkManagerStartFailed. It is not an immediate StartClient=false, scene load, body ACK or snapshot rejection in these attempts.

UTP6.6 RelayLayer.ProcessRelayServerConnection uses maxConnectAttempts*connectTimeoutMS; trace1000ms*2 gives2s. UnderlyingConnectionList.TryConnect returns true only when the underlying DTLS connection is established. RelayLayer checks the elapsed maximum BEFORE enqueuing a BIND. Therefore the BIND error text alone does NOT prove a BIND datagram was sent, lost, or rejected: underlying DTLS can consume the budget too. Attempts3/4 only prove NotEstablished at disconnect. No setting was increased.

Official [DTLS description](https://docs.unity.com/en-us/mps-sdk/networking/dtls-encryption) adds a handshake before the encrypted Relay protocol; [Relay connection flow](https://docs.unity.com/en-us/mps-sdk/advanced-config/connection-flow) distinguishes binding from peer connection. Application.runInBackground is set true by the controller; source PlayerSettings default0 alone is not proof focus caused the failure. GUI focus/frame starvation still needs runtime evidence, not an assumption.

Proven: current build/flush executed, clean local exit, initial Join works, three subsequent attempts fail before transport connection, backend memberships reconciled, creator remains connected. Unknown: actual packet exchange, DTLS progress, bind authentication/response, laptop local/NAT source ports, socket drops/filtering, frame update cadence and service-side response. Wi-Fi/NIC/router/DTLS/service timing or lifecycle of the secure socket are hypotheses, not established root causes. The previous hotspot incident is not substituted for this same-Wi-Fi evidence.

## Diagnostic delivery and next laptop test

No gameplay/transport/recovery fix is claimed for this FAIL. Only read-only diagnostics were added to M0aNetworkTrace: local bound endpoint, driver RX/TX packet/byte totals on lifecycle events; at most6 startup observations per attempt every0.5s, frame/max frame gap, focus and effective runInBackground. Data packets/payloads, keys and tokens are not logged. RX/TX are driver statistics, not proof of specific BIND packets reaching a NIC.

A diagnostic build is delivered to the same `Builds/M6aWindows/DodgeDislodge.exe`. Recovery15s/countdown3s, binding limits, queues, transport, package versions, Cloud/billing and the prior graceful flush remain unchanged. Version/evidence distinction: this new diagnostic build has a different buildGUID; supplied GUI FAIL belongs to fe150419... above. Future logs must identify the diagnostic build.

On the LAPTOP:

1. Copy the COMPLETE new M6aWindows directory (including Data/MonoBleedingEdge), not just exe. Keep current build/profile for route comparisons; use m0a_windows and PlayerB. Save a new Player.log for EACH test.
2. Start a fresh Editor room on the PC. Test initial Join -> Leave -> same code rejoin/Retry with the new trace. Record UTC click times and whether laptop/Editor is foreground. Do not wait10s or change transport/timeouts as a workaround. If first Join succeeds, keep that success in the SAME capture as the following failure.
3. In Administrator PowerShell on the laptop, start the shipped helper BEFORE initial Join:

   ```powershell
   & '.\Builds\M6aWindows\Capture-M6aRelayTrace.ps1' -Label m6a-wifi-rejoin -Seconds 90 -RelayIp 35.247.136.235
   ```

   When working directly from the copied folder use `.\Capture-M6aRelayTrace.ps1`. Helper uses Windows PktMon, filters UDP to this Relay IP/port, logs only128 bytes/packet into a bounded16MiB circular file and stops automatically. It refuses an existing capture/filter set and leaves unfamiliar filters untouched. If the new log's Relay IP differs, pass that actual IP. Packet Monitor requires Administrator because it operates through its Windows driver. Script syntax/help were checked; no packet capture was performed by the agent. [Microsoft PktMon syntax](https://learn.microsoft.com/en-us/windows-server/networking/technologies/pktmon/pktmon-syntax).
4. Save the resulting Desktop/M6aRelayEvidence folder (etl/pcapng/text/counters/context), laptop Player.log and PC Editor.log immediately, before another Play overwrites them. Shipped Collect-M4cNetworkLogs.ps1 collects sanitized Unity logs; on the PC pass the exact active Editor log path. A TCP ping is not a DTLS/UDP test.
5. Repeat with laptop as creator and PC as joiner. Then compare another network route without changing builds/timeouts. Do not mark any of those tests PASS until they are actually run.

Capture can distinguish no outgoing traffic, outgoing-only, incoming handshake/retransmit/error/drop and timing; DTLS-encrypted BIND cannot be read without decryption. Combined with driver counters/socket ports/frame observations, it narrows where to investigate next. Keep originals; do not publish packet/log evidence containing other data.

## Executed checks for this diagnostic delivery (14 October2026)

| Evidence | Actual result / limits |
| --- | --- |
| `Logs/M6a-laptop-rejoin-diagnostic-build.log` | Compile, M1/M2/M3/M4a/M4b/M4c/M6a asset validation, current M4a/M4b/M4c/M6a offline regressions and Windows build PASS, exit0. Fixtures do not prove online recovery or laptop GUI. |
| `Logs/M6a-laptop-diagnostic-cloud` | Real Cloud scripted, same PC Editor headless + Windows batchmode D3D, both exit0: two rooms, one old-room rejoin per room, reversed creator roles, new-room handoff, one injected startup failure followed by Retry. PASS, not laptop GUI/network-loss evidence. |
| `Logs/M6a-laptop-diagnostic-gui-mode-scripted` | Same real Cloud scripted matrix with Windows in normal rendered mode (no batchmode/nographics), both exit0. Still programmatic UI navigation and ONE PC; no physical clicks, no second machine. Startup counters show socket/RX/TX/focus/frame samples; renderer alone does not reproduce laptop performance or packet path. |
| `Logs/M6a-laptop-diagnostic-delivered-smoke.log`, `Logs/M6a-laptop-diagnostic-render` | Actual delivered executable exits0 and generates four native UI Toolkit captures; Play image inspected. No implicit sign-in/room. One native Curl35 connection-reset line is retained; smoke is not a successful network test. |
| `scripts/Capture-M6aRelayTrace.ps1` | PowerShell AST syntax PASS; installed PktMon command help/options checked. No actual packet capture executed. Requires laptop Administrator and refuses pre-existing capture/filters. |
| `Logs/M6a-laptop-rejoin-diagnostic-delivery.json` | All367 validation build source files match delivered SHA256; package/version and runtime trace source parity confirmed. Two log/capture helpers shipped separately. |

Current diagnostic buildGUID: `9a2b1885d54d42fc802f294271905d1a`. Runtime Assembly-CSharp SHA256: `3f4cfbd80eac08441fb5549c467705729afe6712336c5adfc57be860f2b24018`. Supplied laptop GUI FAIL was on the previous fe150419... build; all FAIL evidence stays preserved. No root-cause fix is claimed. The same-Wi-Fi two-PC rejoin remains unresolved pending diagnostic laptop trace/capture. Recovery15s and countdown3s were not changed.

## Capture helper idle-status compatibility correction (14 October2026)

User laptop `pktmon status` returns exactly `Packet Monitor is not running.`. The original guard only searched for `not active`, so it falsely rejected this known idle response before any filters/capture were started. Both scripts/Capture-M6aRelayTrace.ps1 and the shipped Builds/M6aWindows copy now whitelist complete known idle responses, trimming surrounding whitespace. Active, empty, unfamiliar and conflicting multiline responses remain rejected before filter mutations; pre-existing filters remain rejected. No capture belonging to another process is stopped.

Logs/M6a-capture-status-regression.txt records nine status cases plus an existing-filter case, real PowerShell AST syntax and source/shipped SHA256 parity PASS. Tests execute the real preflight code against mocked PktMon responses; they do not start/stop a real capture. No Unity runtime/build change is required for this standalone script correction.
