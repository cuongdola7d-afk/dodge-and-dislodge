# M6a frontend - Main Menu / Play / Lobby

Current evidence,14 October2026: user subsequently reports Editor+laptop GUI Create/Join/Leave now works normally, with both sides switched between Wi-Fi and phone hotspot. User suspects the prior SessionNotFound was caused by entering the wrong room code. This is user-reported manual GUI evidence, separate from agent same-PC Cloud scripted PASS. Earlier FAIL logs/captures remain retained as historical evidence; this report does not establish the root cause of their separate transport failures. See the dated follow-up below.

Actual project: F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge.
Scene: Assets/Scenes/M6aFrontend.unity. Editor menu: Dodge & Dislodge > M6a > Open frontend.
Windows: Builds/M6aWindows/DodgeDislodge.exe. M4c scene/build retained.
Unity6000.6.5f1, NGO2.13.3, MPS2.3.3 and installed packages unchanged.

## Latest user manual GUI confirmation -14 October2026

After the capture investigation, the user reports that creating/joining/leaving rooms works normally on the actual Editor PC and Windows laptop, and that both sides have been switched between Wi-Fi and phone hotspot successfully. Record these operations as USER-REPORTED MANUAL GUI PASS within that reported scope. The user says the previous room-not-found error appears to have been a wrong-code entry; record this as the user's likely explanation, not a packet/API-confirmed diagnosis.

No new paired logs or usable packet timeline were supplied for this successful retest. Exact repetition count/network-role matrix, latency, real outage recovery, kill-process behavior and all broader failure cases are not inferred from this confirmation. Existing same-PC scripted results remain separate. Earlier NetworkManagerStartFailed, SessionNotFound and metadata-only capture evidence remains unchanged in Logs/M6a-laptop-rejoin-20261014 and Logs/M6a-laptop-captures-20261014. Historical investigation sections below describe the failures as they were observed; the current operational status is the successful user retest above.

This update changes documentation only. Current executable, gameplay, recovery15s/countdown3s, packages and Cloud/billing unchanged. No new runtime fix/build/test or Git operation performed for this confirmation.

## Performance follow-up -14 October2026

Current M6a performance/creation work: see docs/m6a-performance.md. Default target60/VSync0, opaque frontend skips covered world while preserving/restoring gameplay camera, cached slideshow images,0.1s display/card refresh with immediate cached action controls. Optional1280x720/-dd-quality low uses retained Mobile URP asset. F8 toggles bounded CSV/HUD/connection timing; no automatic sign-in or room/allocation prewarm. The current optimized build must be retested on Intel620; earlier user GUI Wi-Fi/hotspot success applies to the previous connection checkpoint, not a thermal/performance proof for this follow-up. Recovery15s/countdown3s and physics/NGO settings retained.

## Implementation

Separate UI Toolkit UIDocument, UXML/USS, shared ActionButton.uxml and FrontendTheme.asset. Mockups in docs/art-reference are layout references only, never clickable screen images. Two court PNGs, two prototype character portraits, ball/code/copy/settings/info/triangle icons and connector are independent generated temporary assets. Generate-M6aArt.ps1 recreates them; no final character/background artwork is claimed.

Main only: logo as real text + separate ball image; horizontal PLAY/CHARACTER/QUIT staggered along orange curve. Selected/hover/focus button grows10%, fills rounded blue background without border, shows left triangle. Other buttons show text. Settings/info bottom right; local master volume/slideshow settings. CHARACTER explicitly says coming later.

Play: player name24, Create private room, Join via code only, validation/status/busy. Anonymous Authentication/profile arguments remain separate from display name. No Quick Match. Cancel invalidates controller scope, drains pending SDK calls, cleans late handles before returning Main; it does not pretend HTTP was cancelled. Back/retry disabled until cleanup is complete.

Lobby: stable Auth-bound two slots, names, YOU, ready states, waiting/connecting distinction, Copy, Ready/Cancel ready and Leave. Membership is not NGO/snapshot readiness. Ready uses existing authority M4a RPC; both ready starts existing3s preparation automatically, no Start button. Guest waiting-room Leave preserves creator room; creator closes it. Match/forfeit/rematch/recovery/gameplay remain the existing M4c flows and prototype gameplay HUDs.

Fullscreen frontend blocks gameplay input and hides underlying prototype HUDs. On preparation/gameplay it blurs text focus, hides the visual tree, releases picking/input and shows the existing HUD. Modal navigation disables underlying screen controls. Opening Esc during gameplay continues existing rules (local input menu only, no online pause).

## Tuning

Assets/M6a/FrontendTheme.asset: palette, built-in font, spacing24, hover1.1, slideshow hold14s/fade3s, all image references.
Assets/M6a/UI/Frontend.uss: shared layout, type sizes, radius, secondary/state colors and margins.
Assets/M6a/FrontendPanel.asset:1920x1080 reference, ScaleWithScreenSize, width/height match0.5.
UXMLs can be opened in UI Builder. UI art is temporary and explicitly labeled in the frontend.

## One-screen manual checklist

1. Open M6a scene in Editor, Play. See only Main Menu/logo. Mouse hover and Tab/focus select one item at10%; text remains horizontal. Test CHARACTER/Back, Settings volume/slideshow/Back, info/Back and Quit/Cancel (Confirm Quit stops Play in Editor; closes Windows). Wait through a slow crossfade.
2. PLAY: name empty, code empty or punctuation -> current validation; no SDK operation. Edit name, Create; while busy spam button (one operation only). Cancel during sign-in AND during Creating/Joining; wait for cleanup, return Main, then create/join again.
3. Start Windows from project:
   & '.\Builds\M6aWindows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name PlayerB
   Editor profile m0a_editor. Editor Create, Copy code; Alt+Tab Windows PLAY/Join. Names/YOU/blue-orange slots agree. Never mark a LobbyOnly peer READY before NGO/snapshot.
4. Both Ready -> existing3s countdown/gameplay, no extra Start. One Ready waits; Cancel ready works. No logo on Play/Lobby/gameplay. Text focus does not block WASD/F/charge after gameplay starts; UI-origin clicks do not throw.
5. In waiting room guest Leave -> creator remains, empty opponent shows Waiting. Guest joins same code again. Creator Leave -> guest returns Play with room-close message and no old roster/code. Recreate without restart.
6. Invalid/closed/full room code -> current error, clean state, valid code works next. Fail a Join on the laptop route under investigation; compare Wi-Fi/hotspot, keep paired logs.
7. Regression gameplay: movement/F/hold-release/Q/E/G-drop, match/rematch, Esc focus switching, existing TEST recovery15/countdown3, timeout -> fresh room. TEST is not real-loss evidence.

## Evidence and limitations

Executed on 2026-10-14 (Asia/Saigon), using the validation copy of the current project while the user's original Editor remained open. Changes/new assets/build are delivered to the actual project above. Existing gameplay scene/config assets were not overwritten; the new M6a scene was prepended to Build Settings without replacing existing entries.

| Evidence | Result / actual scope |
| --- | --- |
| `Logs/M6a-ui-final.log` | PASS: real runtime UI Toolkit tree with scripted NavigationSubmit/focus; name validation prevents SDK calls; focus/scale; Main-only logo; hidden picking/input release; Settings/info/Quit-cancel modal disables/restores underlying controls. Headless; no physical mouse/keyboard. |
| `Logs/M6a-full-regression.log` | PASS: existing offline M0a-M4c regressions, native collider tests and two-peer local UTP/NGO fixture scenarios for ball/turn/pickup/body/pause/takeover/ACK. Auth/Lobby are fixtures for this suite, not Cloud evidence. |
| `Logs/M6a-build-delivery.log` | PASS: compilation, asset validation, name/code validation, installed SDK bridge check, M4a/M4b/M4c regression and Development Windows build. Existing package analyzer/deprecation warnings remain; no compilation errors. |
| `Logs/M6aRender-3/*.png` | Actual Windows D3D11 UI Toolkit panel renders: Main, focus selection, Play and CHARACTER. Visually inspected; triangle and selected/unselected text fixed after earlier render evidence. Not physical GUI clicks. |
| `Logs/M6aCloud-4/lobby.png` | Actual Windows Lobby renderer using real two-peer Cloud snapshot; names, YOU, portraits, status, room code/Copy and Ready layout visually inspected. |
| `Logs/M6aCloud-4/{host,guest}.txt`, `Editor.log`, `Windows.log` | PASS, two distinct Authentication profiles on one PC: cancel during sign-in; cancel in-flight SDK Create and drain/cleanup late completion; create/join via UI events; NGO + snapshot readiness; Lobby identity/Copy; first Ready waits; both Ready -> existing 3s Preparing -> Playing; hidden frontend releases input; guest Playing Leave -> whole-match VoluntaryLeave result; creator cleanup. Flow `ready` deliberately does not include waiting-room immediate rejoin. |
| `Logs/M6aCloud-2` / `M6aCloud-3` | PARTIAL / FAIL retained. Initial real Cloud Create/Join/Lobby worked. Guest waiting-room Leave cleaned locally and returned Play; creator stayed Waiting with an empty opponent. Immediate same-code rejoin failed with NetworkManagerStartFailed. Cloud-3's explicit UI Retry also failed after completed local/membership cleanup. Do not mark rejoin/retry online as passed. |
| `Logs/M6a-delivered-smoke-final.log`, `Logs/M6aRender-final` | PASS (exit0): delivered Windows executable starts the M6a scene and renders all four frontend views, without starting a room implicitly. One native startup Curl35 connection-reset message was recorded; this render smoke is not a networking PASS. |
| `Logs/M6a-delivery-receipt.json` | Build copy hash parity, unique new asset GUIDs and package/version parity recorded. |

Cloud-2 failure timeline (UTC; see paired logs): guest NGO connected 21:15:52.296, session API completed 52.975, readiness2 then Leave around53.611; next Join attempt began53.759 with stopped NGO and invalid/cleared Relay endpoint. A fresh SDK configuration/allocation tag arrived55.651; NGO disconnected before connecting at56.745; failure and cleanup completed57.641. Cloud-3 repeated this immediate rejoin failure and failed the following explicit Retry. Fresh allocation tags and completed cleanup are evidence against simply reusing the old local Relay configuration; they do not identify why DA refused/did not complete the new handshake. No BIND error is present in these new attempt timelines. The old laptop hotspot BIND screenshot is separate evidence.

No runtime networking timeout/queue/transport workaround was added for this failure. Recovery15s/countdown3s and existing authority rules remain unchanged. Preserve these FAIL logs for the ongoing networking investigation; manual waiting-room rejoin and failed-Join -> valid room need further verification.

Earlier failed UI/build/probe attempts are retained: importer/panel binding and fixture focus issues were fixed before final validation; Cloud-1 ignored a same-frame disabled Cancel in the fixture (not a passed cancellation test). Cloud-4 waits for the real Cancel button to be enabled and confirms late-handle cleanup. Cosmetic render changes were checked in actual Windows renders.

### GUI and network cases still to run

No physical mouse/keyboard GUI test was performed by the agent. The screenshots above are actual runtime renders; UI navigation/focus was scripted. Run the one-screen checklist above, particularly hover/Tab, real editable text, Settings/info/Back, Cancel during both Create and Join, Ready/Cancel Ready, leaving/recreating, and WASD/F/hold-release after leaving text focus. Test at 1920x1080 and 1366x768; other aspect ratios remain unverified.

Waiting-room creator Close -> guest menu, invalid/full/closed code -> retry, delayed versus immediate guest rejoin and fresh-room retry after failure remain manual/Cloud follow-ups. The same-PC Cloud-4 test does not prove these omitted cases. Slideshow interpolation is implemented; full slow transition and physical slider clicks need GUI observation.

Two machines/two networks, phone hotspot, real network loss/kill, gameplay reconnect and latency were not tested for M6a. Prior laptop hotspot BIND failure and subsequent user-reported Wi-Fi Join success remain in `m4c-network-investigation.md`; do not claim M6a fixes that route.

No Git, package upgrades, Cloud configuration or billing changes.

## Immediate guest Leave/rejoin fix - 14 October 2026

### Proven first failure and comparison

The earlier timeline was incomplete: the FIRST Relay error in `M6aCloud-2/Windows.log:1169` and `M6aCloud-3/Windows.log:1195` is `Relay allocation maximum connected players limit reached.` The same rejection occurs on Cloud-3 Retry. It precedes the generic NGO/SDK error; it is not a BIND no-response or a wrong scene error.

Cloud-3 UTC13 October:

| UTC | State/event |
| --- | --- |
| 21:21:05.554 / 06.229 | First NGO connected / session API completes; snapshot reaches ready2. |
| 21:21:07.729 / 07.773 | Guest transport shutdown / UI Leave cleanup completes. |
| 21:21:07.778 | Immediate Join begins: no session, NGO stopped, original UTP and cleared allocation. |
| 21:21:09.660 | SDK supplies a NEW DA allocation tag; native driver starts. |
| about 21:21:10.774 | Relay rejects at capacity; UTP disconnects, NGO never completes handshake. |
| 21:21:11.520 / 11.779 | SDK NetworkManagerStartFailed / membership reconciliation and local cleanup complete. |
| 21:21:14.074 / 15.166 | Retry has another NEW allocation, receives the same capacity rejection/disconnect. |
| 21:21:16.037 | Retry cleanup completes. |

`M6aRejoin-M4c-before` reproduces this through the actual M4c scene/build and the same RunAsync/ConnectAsync path used by its IMGUI buttons, without the M6a frontend. Guest Leave completes07:01:42.994 UTC14 October; immediate Join begins42.998, starts a fresh driver44.763, receives Relay rejection / AllocationInvalid45.868, then NetworkManagerStartFailed. Both processes exit1. This excludes M6a UI input/navigation as the source of the capacity failure.

New event-only diagnostics record UTC/realtime, process/attempt, transport callback source attempt/component, NGO listening/connected/shutdown/client/server roles, driver-created state, Relay state, configuration/allocation tag, handler-start invoked/completed/faulted and intentional Leave/cleanup. Payloads, tokens and Relay keys are never logged. Old driver reuse/callback corruption was not found: new attempts have stopped/restored local state and new allocations; Relay explicitly rejects at capacity.

### Source and surgical fix

Installed UTP6.6.0 `SimpleConnectionLayer.ProcessDisconnecting` first queues OUDP Disconnect; its next receive pass disconnects the lower Relay connection. RelayLayer processes that transition on the following pass and sends Relay DISCONNECT. NGO2.13.3 `UnityTransport.Shutdown` performs only ONE ScheduleUpdate before DisposeInternals, so the lower-layer disconnect is discarded and the old service connection occupies a slot until expiry. A new allocation still tries to connect to the same DA service, causing the capacity rejection.

`M0aNetworkShutdown.FlushDaDisconnect` now uses installed PUBLIC APIs: UnityTransport.GetNetworkDriver / DisconnectLocalClient and three synchronous driver updates plus send flush. It is called for intentional Leave AFTER recovery is cancelled or forfeit is confirmed, BEFORE the Lobby Leave/Delete operation can shut down/dispose the live driver. It applies only to a live established DA/CMB Relay client. ServerClientId is cleared by the first disconnect, so repeated calls cannot send another disconnect for that connection. Normal SDK/Lobby cleanup, awaited NGO stop, handler retirement, generation guards and service membership reconciliation remain in place.

There is no sleep, TTL wait, queue increase, timeout increase, transport replacement or package patch. This releases the CONNECT relationship/slot; it does not claim the old Relay allocation itself was deallocated with CLOSE. Unexpected outage/recovery behavior and the existing recovery quiet gate are unchanged: original15s deadline and3s resume countdown remain.

The first experimental placement in fallback StopAsync was too late: `M6aRejoin-M4c-after1` still FAILs and has no graceful-drain marker, because the driver was already stopped. This FAIL is retained. Moving the flush before Lobby Leave fixes the actual lifecycle ordering.

[Official Relay protocol](https://docs.unity.com/en-us/mps-sdk/advanced-config/relay-message-protocol) distinguishes DISCONNECT from CLOSE. The fix uses the installed UTP implementation, not handcrafted service packets or new Cloud settings.

### Executed verification

| Evidence | Actual result/scope |
| --- | --- |
| `Logs/M6a-rejoin-relay-wire2.log` | PASS, real installed UTP layers and local UDP with a protocol simulator: after native disconnect,1 or2 driver updates emit0 Relay DISCONNECT;3 emit exactly1 before disposal. Dispose does not emit the missing packet. Offline fixture, not Auth/Cloud/DTLS/GUI evidence. Initial compile FAIL retained in `M6a-rejoin-relay-wire.log`. |
| `Logs/M6aRejoin-M4c-before` | Real Cloud scripted FAIL before effective fix, actual M4c Editor scene and M4c Windows comparison build. |
| `Logs/M6aRejoin-M4c-after2` | Real Cloud scripted PASS, both exit0:4 rooms, alternating Editor/Windows creators,3 immediate rejoin cycles in each room =12 successful old-room rejoins;3 new-room handoffs and3 injected startup failures followed by explicit Retry. |
| `Logs/M6aRejoin-frontend-after1` | Same matrix through M6a real UI navigation events, both exit0:12 old-room rejoins;3 new-room handoffs;3 startup failure -> cleanup -> Retry. Snapshot room/identity/slot/readiness checked; new rooms stay round0/Waiting; old creator can close its previous room after the next creator is already in its new room. |
| `Logs/M6aRejoin-recovery-regression` | Real Cloud scripted PASS, both exit0: single startup endpoint failure -> retry, TEST disconnect+6s recovery guest then authority, full frozen snapshot/ACK, original15s deadline,3s countdown, timeout then fresh room2/2/no old state/no duplicate players. TEST uses working internet; not actual outage evidence. |
| `Logs/M6a-rejoin-full-offline.log` | PASS exit0: existing full native/local NGO regression suite, room cleanup/callback/authority/snapshot/body/movement/ball/pause/ACK checks. Local Auth/Lobby fixtures, not Cloud or GUI. |
| `Logs/M6a-rejoin-build-final.log` | Compile, real asset validation, installed bridge/regression and M6a Windows build PASS exit0. |
| `Logs/M6aRejoin-ui-full-final` | Both exit0: original full M6a UI Cloud flow now passes Cancel/sign-in, late SDK Create cleanup, Create/Join/Lobby/Copy, guest Leave + immediate rejoin (no Retry needed), both Ready ->3s Playing and whole-match VoluntaryLeave/forfeit. Same-PC scripted UI events. |
| `Logs/M6a-rejoin-ui-checks-final.log` | Runtime UI fixture PASS exit0, focus/scale/validation/logo/modal/input release. Headless scripted events, not physical GUI. |
| `Logs/M6a-rejoin-delivered-smoke.log`, `Logs/M6a-rejoin-render-delivered` | Delivered Windows startup/native UI rendering PASS exit0, no implicit room. One native Curl35 startup reset message retained; this is not a network/physical-GUI PASS. |
| `Logs/M6a-rejoin-delivery-receipt.json` | All367 source build files SHA256 match delivered copy; actual scene asset dependencies and packages/version match validation copy; collector shipped separately. |

Both repetition matrices check actual NGO connection plus snapshot readiness, not service membership alone. There are ZERO capacity rejections in the passing repetition logs. Each failure/Retry test diverts ONLY that startup's Relay endpoint to loopback:1 via an opt-in development fixture; it exercises real SDK/UTP startup failure and exact membership cleanup but does not demonstrate Wi-Fi/hotspot loss. No automatic retry was added to normal UI; the probe presses Join again after cleanup.

All original FAIL logs remain. Bounded event timelines/counts/source hashes are in `Logs/M6a-rejoin-investigation`. Comparison Windows build remains in the validation copy `Builds/M6aCompareM4c`; it was not delivered over the user's M4c build.

### One-screen GUI retest checklist

No physical mouse/keyboard GUI was exercised by the agent in this fix. The matrix uses NavigationSubmit/focus events, while the comparison uses the M4c controller path. This is real Cloud scripted evidence on ONE PC with two Authentication profiles, not two machines/networks.

1. Open M6a scene in Editor, PLAY/Create as PlayerA. Run Windows M6a with `-dd-profile m0a_windows -dd-name PlayerB`, PLAY/Join code. Wait for both Lobby cards to finish synchronization.
2. In Windows, Leave Room/confirm. As soon as Join becomes available after cleanup, join the SAME code again; do not add a10s wait. Repeat3-5 times. Creator stays in room and Ready states remain valid; no ghost player/body or old room message.
3. Reverse roles: Windows Create; Editor Leave/rejoin immediately,3-5 times.
4. Guest Leave -> Create NEW room immediately while the old creator still waits in the old room. Old creator Leave/close old room -> Join new code. Repeat in both directions. New room must be round0/Waiting with fresh state; closing old room must not close the new room.
5. Failed Join -> cleanup -> explicit Retry: test an invalid/closed/full code then a valid code. Separately preserve logs for any REAL NetworkManagerStartFailed, then Retry the valid room without restarting. Scripted loopback startup failure is separate from these GUI/network cases.
6. Both Ready ->3s preparation -> Playing. Leave/forfeit still ends the match. Test TEST reconnect6s both directions and timeout -> new room. Keep original15s recovery and3s countdown; record any failures and collect paired logs immediately.
7. Repeat the same Leave/rejoin matrix on the actual Editor+laptop Wi-Fi arrangement and phone hotspot, unchanged build/profiles. A remaining hotspot BIND error is a different failure; this fix does not establish hotspot/outage/kill reliability.

Collect both logs with shipped `Collect-M4cNetworkLogs.ps1`, explicit Editor log path, UTC action times and a label such as `m6a-wifi-rejoin` / `m6a-hotspot-rejoin`. Keep FAIL originals. Do not equate Lobby2/2 with connected/snapshot ready2.

Previous flush-fix delivery (before the read-only diagnostic follow-up below): `Builds/M6aWindows/DodgeDislodge.exe`. Runtime assembly SHA256 `6200e937ad2089449792b2f830fc05d9faff7e59650fa6b1ab37d6e085bb957d` is identical for delivered M6a, validation M6a and the M4c AFTER-fix M4c comparison build. The comparison output folder was rebuilt between experiments; BEFORE/FAIL raw logs, source event samples and hashes remain retained. No existing M4c executable was overwritten. Physical GUI and two-machine follow-ups remain unchecked for this fix.


## User GUI FAIL follow-up on same Wi-Fi -14 October2026

User created in Editor and joined/left/rejoined on laptop. Supplied Player2.log/Editor.log confirm current rejoin-fix build and graceful3-pass execution. First Join reaches NGO/ready2; three subsequent rejoin/Retry attempts fail around2s at/before Relay binding, with explicit BIND no-response on attempt2, ZERO capacity rejection and confirmed local/membership cleanup. This does not invalidate the scope of the same-PC scripted PASS, but two-PC GUI remains FAIL and the underlying cause is unresolved. Full paired timeline, preserved FAIL evidence, diagnostic build scope and laptop capture steps: docs/m6a-laptop-rejoin-investigation.md. No gameplay/network timeout adjustment was made.


Diagnostic follow-up delivered14 October2026: buildGUID `9a2b1885d54d42fc802f294271905d1a`, runtime SHA256 `3f4cfbd80eac08441fb5549c467705729afe6712336c5adfc57be860f2b24018`. Compile/assets/offline regressions and two new same-PC Cloud scripted matrices PASS (batchmode and normal rendered Windows); each tests two creator roles/old-room rejoin/new-room handoff/injected failure->Retry. No physical GUI/two-PC rejoin PASS. Read-only startup samples are bounded to6 per attempt and include local UDP endpoint, driver RX/TX totals, frame gap/focus/runInBackground. Use shipped Capture-M6aRelayTrace.ps1 on the laptop to retain a success/failure packet comparison; no packet capture has been run by the agent. Full receipt/results and remaining hypotheses are in the investigation document above. No network timeout or gameplay behavior changed.


## Two supplied laptop recordings -14 October2026 follow-up

See docs/m6a-capture-followup-20261014.md and Logs/M6a-laptop-captures-20261014. Capture1 ended before Create/Join; capture2 covers guest Leave and Lobby SessionNotFound requests, with no new DA startup. Both pcapng contain0 packets; metadata-only output is not packet-loss evidence. Player4 separately proves two generic startup failures (one Relay Established by disconnect, one NotEstablished), each followed by successful NGO Join/Retry, then16 SessionNotFound failures before transport configuration. No root-cause fix/blanket GUI PASS. Helper now retains startup/flags/version and validates packet blocks; source/shipped copies match. Offline parser/guard tests PASS, no new Cloud/GUI runtime test or native capture run by the agent. Start a180s capture AFTER the Editor room/game are ready and immediately reproduce Join/Leave/rejoin; retain current code/error screenshots and both logs. No executable rebuild needed for standalone helper correction.


Final two-room repetition, regression-rejoin-final-short: both processes exit0, BOTH creator/guest directions, two immediate same-room rejoins total, new-room handoff and one injected startup failure -> exact cleanup -> explicit Retry PASS. Real Cloud same-PC SCRIPTED; no laptop/physical GUI/outage proof. This does not erase the longer four-room attempt's319s provisioning FAIL. All build/hash/identity/scope details are in Logs/M6a-performance/delivery-receipt.json. Current delivery: Builds/M6aWindows/DodgeDislodge.exe.


## User manual and Create timing follow-up -15 October2026

User confirms laptop GUI Leave/rejoin now works on Wi-Fi and hotspot; GPU drops roughly98% to80%, with less perceived heat (no measured temperature). Preserve the historical FAILs separately. Latest Create investigation identifies the old319s failure at SDK Relay-code polling timeout,315s default; root service/publication reason unresolved. Actual new Cloud scripted sequence: first Create40.023s, after Leave6.549s, Cancel during DA HTTP drained, after Cancel6.433s. Final build two-peer role reversal/rejoin/failure->Retry and Ready3s->Playing checks PASS on ONE PC, no physical GUI clicks/two-machine result claimed. See [m6a-create-timing.md](m6a-create-timing.md) for per-step evidence, Cancel limitations, build identity and laptop capture checklist. Recovery15s/countdown3s/gameplay/60FPS retained; no next UI milestone.

Cancel UX follow-up,15 October2026: MPS2.3.3 has no CancellationToken for Create/Join/DA Relay-code polling. Cancel now returns to the UI immediately, retires the attempt, clearly displays that SDK drain/cleanup is still running, and locks Create/Join until safe. Late creator handles delete their exact lobby; a remembered exact lobby ID covers the no-handle polling path. Cleanup failure remains locked with `RETRY CLEANUP`; it is never presented as complete. Final validation build and offline asset/regression checks PASS. `Logs/M6aCancelCloud-final-20261015` Cloud scripted PASS: Cancel acknowledgement1ms, late cleanup/membership0, injected cleanup failure remains locked, explicit retry succeeds, and subsequent Create succeeds. Same PC/scripted UI only; laptop physical click during a long Relay poll is still for the user to verify. Recovery15s/countdown3s/60FPS unchanged. Packet capture investigation is separate.

The exact delivered executable was also rerun with `-dd-connect-trace 0`: `Logs/M6aCancelCloud-trace-off-20261015` repeats all five attempts PASS, including1ms acknowledgement, membership0, injected cleanup failure/Retry and subsequent Create. The exact lobby tracking therefore remains active without diagnostic output; it does not depend on FPS/connection tracing being enabled.

Delivered build: `Builds/M6aWindows/DodgeDislodge.exe`, buildGUID `7c2164421c274e608daac57e3e1999be`; runtime assembly SHA256 `571181448CF25494CCAFB0BBB5C3C6D05F9E956C463C9FEE380EB7A1AAA88156`. Validation and delivered runtime hashes match. Build log: `Logs/M6a-cancel-build-delivery.log`.


### Create #4 diagnostic follow-up (2026-10-15)
See [PlayerX analysis](m6a-create-playerx-analysis.md). New Windows build captures native Disconnect reason before NGO shutdown and separates game/SDK stop requests from native failure. Full compile/assets/offline checks and one same-PC scripted Cloud rejoin/failure->Retry matrix passed. No laptop GUI reproduction. Copy the whole M6aWindows folder; run with a fresh `-logFile`, then capture one successful and one failing Create if reproducible. Do not infer the laptop reason from the deliberately injected loopback failure. Keep both logs; first Disconnect reason/handshake and earlier stop intents are the relevant new evidence. Recovery15s/countdown3s/60FPS unchanged.


### Relay publication and isolated fresh A/B — 15 October 2026
Latest build: Builds/M6aWindows/DodgeDislodge.exe (copy entire folder). See [publication investigation](m6a-relay-publication.md) for installed SDK ordering, natural315s FAIL, correlation IDs and observation limits; [fresh A/B](m6a-fresh-connect-ab.md) for configuration source, measured results, laptop commands and GUI checklist. Fresh defaults to2; `-dd-fresh-connect-attempts 4` enables bounded experiment only for fresh connections. Recovery remains2/15s/3s. Compile/assets/offline and same-PC Cloud scripted matrices PASS; no new laptop/two-machine GUI claim. All natural and injected FAIL logs retained separately. User-reported latest laptop Cancel/Cleaning PASS is manual evidence from user, separate from these scripted runs.


Latest delivery decision: [M6a connection solution](m6a-connection-solution.md) supersedes the earlier default2 / wait-for-entire-SDK-poll policy. Fresh default4; attempt-scoped DA polling cancellation at awaited request boundary; recovery unchanged. Historical A/B and FAIL evidence above remains valid.
