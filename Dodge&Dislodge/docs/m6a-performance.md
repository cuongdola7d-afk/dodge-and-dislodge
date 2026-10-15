# M6a performance and Create timing -14 October2026

Actual Unity project F:/Dodge&Dislodge/dodge-and-dislodge/Dodge&Dislodge. Scene Assets/Scenes/M6aFrontend.unity; executable Builds/M6aWindows/DodgeDislodge.exe. No M6b, Git, package upgrade or Cloud/billing configuration change. User's prior manual two-machine Wi-Fi/hotspot Create/Join/Leave PASS is retained as its own evidence.

## User report / measured scope

User laptop: Intel HD Graphics620, Task Manager GPU3D around98% in game and1% after closing; USB and SSD similar; feels hot with NO measured temperature. No direct Intel620 access. Neither laptop performance nor temperature is marked PASS.

Agent hardware: Windows11 Enterprise10.0.26200, Ryzen5 5600X6 cores/12 logical processors, RTX5060 driver32.0.15.9186, approximately32GiB RAM, D3D11, display reports60Hz. Before/after timed WINDOWS games were visible/windowed and actually rendered; peer was an Editor batch/nographics instance on the SAME machine. Input/navigation was scripted, not physical GUI clicks. GPU draw/timing and native screenshots distinguish render measurements from headless fixtures. Process CPU% is normalized over12 logical processors. GPU3D values are sampled per-process3D-engine maximum, not a whole-device/thermal reading; sample counts are retained, often small.

Logs/M6a-performance contains bounded logs, CSVs, Windows GPU counter samples, native screenshots, original source hashes/backups, retained FAILs and measurements.json. Summaries use windows at least4.5s, excluding the first Main startup/shader window. Baseline legacy Gameplay label includes Preparing/terminal boundary samples; final observer distinguishes Playing. Do not treat the comparison as a laboratory latency/steady-action benchmark: players stand still and no full gameplay input stress was measured.

## Audit before optimization

Original PC Quality vSyncCount0 and no application frame cap; raw actual standalone render measurement proves the player was rendering hundreds/thousands of FPS. Development Build=True, no script-debug/autoconnect-profiler flag. Default project screen settings1024x768, but actual resolution follows launch/user/display preferences; controlled comparison explicitly used1920x1080 windowed. Default PC_RPAsset: renderScale1, HDR, depth/opaque copies, main-light2048 shadows. M6a frontend left the court camera enabled/mask-1/HDRtrue behind its opaque UI.

Play/Lobby performed tree queries/card/label refresh every frame. Slideshow assigned both background images every frame even during hold. These are confirmed redundant presentation operations. Log/error counting recorded no repeated error/exception in successful measured runs. No service/Auth/room allocation occurred during Main/Menu sample holds. Existing slideshow updates stop when frontend is hidden; network/gameplay remains active by design when appropriate. Existing UI scheduler callbacks retain generation guards.

The first attempt, baseline-cloud, had draw count0/no GPU timing despite thousands of updates. It is retained but EXCLUDED from actual render comparisons. Its IPC barrier race also caused a fixture FAIL. The next baseline-rendered acquired real render samples, then its second-Create test clicked before the frontend refreshed the button; timing samples remain usable, but the whole fixture is NOT PASS. Atomic barriers and waiting for an enabled UI control corrected ONLY the fixture, not gameplay/networking.

## Applied presentation changes

- Default target60FPS with VSync0. [Unity desktop targetFrameRate](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/application/targetframerate) is overridden by nonzero VSync. Our explicit matching60Hz VSync1 trial still rendered800-1300FPS on this machine: budget FAIL retained in after60-rendered, although its Cloud flow passed. Exact driver/display reason is unknown. Default uses measured working software cap. Optional VSync matching policy handles60/59.94/120/240Hz;75/144/360Hz fall back to software. Explicit opt-in VSync must be checked against measured FPS; config alone is not success.
- Opaque Main/Play/Lobby keeps a UI camera but mask0, no HDR/depth/color copies/post-process behind frontend. Entering gameplay/closing frontend restores the original camera flags; no physics collider/network object is disabled.
- Display/card refresh every0.1s while cached action controls, screen switching and input guards update immediately; callbacks still use controller generations. Background images are cached on slide change, fade runs at render cadence, and invisible fade layer is hidden during holds. Same art/logo/character placeholders and UI layout.
- Optional -dd-quality low uses the existing Mobile_RPAsset through a direct theme reference (so it is included even though the Mobile quality tier is excluded from Standalone). It uses renderScale0.8 and no depth/opaque copies; gameplay shaders/physics are unchanged. At1280x720 the3D internal scale is approximately1024x576, UI remains native720p. Default retains PC pipeline/quality.
- Only presentation knobs live in Assets/M6a/FrontendTheme.asset: TargetFramesPerSecond60, VSyncWhenExactMultiplefalse, SkipCoveredWorldtrue, StatusRefreshSeconds0.1 and LowQualityPipeline reference. Physics settings, NGO tick30, fixedDelta0.02, recovery15s/countdown3s unchanged. Ball already substeps elapsed gameplay time using its existing MaxStep/PublishSeconds; those were not changed.

## Actual before/after numbers

Values are FPS / average wall frame milliseconds. GPU frame times are milliseconds, NOT utilization.

| Screen | Before1080PC FPS/ms | Software60 + optimized1080PC FPS/ms | Software60 +1280x720Low FPS/ms | GPU ms before /1080after /720Low |
| --- | --- | --- | --- | --- |
| Main | 1279.2 / 0.78 | 60.0 / 16.66 | 59.9 / 16.70 | 0.505 / 0.233 / 0.058 |
| Play | 1146.4 / 0.87 | 59.3 / 16.85 | 58.5 / 17.10 | 0.521 / 0.292 / 0.116 |
| Lobby | 728.5 / 1.37 | 60.1 / 16.65 | 60.0 / 16.66 | 0.497 / 0.255 / 0.072 |
| Playing | 404.5 / 2.47 | 60.0 / 16.66 | 60.0 / 16.66 | 0.584 / 0.718 / 0.268 |

Observed stable FixedUpdate frequency remains approximately50/s. NGO config remains30 ticks/s. After1080 Playing windows keep advancing game/round clocks by approximately5 seconds per5-second wall interval; Preparing is separately labeled. CPU frame timing includes waits, so its rise to16.67ms after cap is pacing, not evidence CPU work increased.

Per-process3D sampled mean before->1080after: Main59.94->1.70%, Play54.17->1.84%, Lobby37.16->1.84%, legacy Gameplay18.41->Playing2.74%. CPU normalized%: Main21.90->2.03, Play19.40->1.97, Lobby16.47->2.20, legacy Gameplay14.96->Playing3.50. Sparse external counter samples are approximate; they are not Intel620 results. GPU frame clocks can change with frequency/power state, so GPU milliseconds alone are not equivalent to utilization.

Allocation is not eliminated: about25KiB/frame in Lobby and77KiB/frame in Playing with observer/debug HUD/network state active. The underlying gameplay/debug allocations were not fully attributed by an allocation-callstack profiler or refactored in this task. Limiting frame count reduces total allocation/work per second; do not claim all per-frame allocation is fixed. Measurement itself has overhead, and no temperature was measured.

| Measured case | BuildGUID |
| --- | --- |
| baseline-rendered | cb1d87d01719403c91c76afb1e0cb8b0 |
| after60-rendered | 38936c5f829742a1b05767fd64e65727 |
| software60-rendered | 38936c5f829742a1b05767fd64e65727 |
| final60-1080 | b103c86360d94060b475ce2f297dc999 |
| final60-720-low | b103c86360d94060b475ce2f297dc999 |

These measured builds precede the final readable observer-label/ACK-observability follow-up. Those later changes do not alter cap/render policy/gameplay, but final delivery identity and post-delivery smoke/testing are recorded separately in delivery-receipt.json. Physical GUI success is not inferred from scripted input/screenshots.

## Create timing: evidence, not a promise of faster Cloud provisioning

Opt-in M6a CONNECT records UTC + monotonic Stopwatch elapsed/interval, process tag and operation attempt. It covers cleanup-state check, services init, anonymous auth/cached auth, session API begin, SDK DA configuration received, transport start, transport Connect, local NGO connected, network handler completion, session API completion and local snapshot ready (or explicitly snapshot-pending). Intentional Leave now records cleanup duration for comparison with the next request. Retired callback attempts and remote-peer NGO connection events cannot masquerade as the current local readiness marker. No token/Auth identity/payload is emitted by these new metrics.

Installed public MPS API provisions Lobby/session AND DA/Relay before ConfigureNetwork. It does NOT expose separate HTTP-start/finish events for each internal request to this hook: session-and-DA-provisioned is a COMBINED interval. It would be inaccurate to invent separate Lobby/Relay timings. HTTP RTT/backend queue/poll/retry within that interval remains unknown; no package/internal SDK patch was made.

Examples (actual real Cloud, same machine):

| Run / Create | Total to local snapshot | Services+Auth | Session/DA provisioning | Result |
| --- | --- | --- | --- | --- |
| baseline-cloud first |9.033s |1.253s |5.448s | Created; fixture later failed IPC |
| after60-rendered first |8.542s |0.649s |5.542s | PASS |
| after60-rendered repeated |22.262s |Auth cached |19.941s | PASS |
| software60-rendered first/repeated |9.628s /6.502s |first init/sign-in; repeated cached |see raw phase rows | PASS |
| final60-1080 first/repeated |8.656s /38.903s |first init/sign-in; repeated cached |repeated approximately35.5s | PASS |
| final60-720-low first/repeated |9.060s /6.468s |first init/sign-in; repeated cached |see raw phase rows | PASS |

Repeated Create can be slower despite cached auth and60FPS/low CPU while waiting. Measured slow time is predominantly before SDK configuration, not NGO start or a blocked render loop. Network/service variability or internal request/retry timing is a hypothesis; underlying cause has not been measured separately. Init/auth around0.65-1.25s does not explain20-39s creates. Sign-in was NOT moved to Main, no room/allocation pre-created and no extra delay/retry/timeout added. This task improves local render pacing and observability; it does not claim the Cloud provisioning delay is fixed. Laptop cold/warm timings still need capture.

## Observer on/off and data

Press F8 on any M6a screen to toggle measurement. It uses a non-picking UI label in frontend and passive debug label in gameplay; it does not consume gameplay/UI input. Or launch with `-dd-perf 1`. Stats log/CSV every5s and on screen changes, bounded to120 rows/10min per activation. F8 off stops recorders, capture calls, log subscription and closes CSV;60FPS policy remains. No per-frame string log/stack trace. First failures remain in normal Unity logs. Optional -dd-perf-output gives a CSV path; subsequent toggles append rather than erase it.

Default CSV folder: Application.persistentDataPath/Performance; exact path appears in [M6a PERF CONFIG] in Player.log. Unsupported CPU/GPU/GC counters are blank/N/A, not zero-success. Wall FPS, p95 (0.25ms histogram resolution), CPU frame/GPU frame time, process CPU%, GC bytes/frame, draw count, FixedUpdate frequency, resolution, cap/VSync/focus, errors/warnings and gameplay/round clock are recorded. [Unity Frame Timing Manager](https://docs.unity.com/en-us/engine/6000.6/manual/analysis/graphics-performance-profiling/profile-rendering/frame-timing-manager/get-timing-data) supports these timing fields; Frame Timing Stats is enabled for the build. GPU ms does not replace Task Manager utilization or a thermal sensor.

From actual project root:

```powershell
& '.\Builds\M6aWindows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name PlayerB -dd-perf 1
```

Same executable, lower render comparison:

```powershell
& '.\Builds\M6aWindows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name PlayerB -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -dd-quality low -dd-perf 1
```

Diagnostic uncapped `-dd-fps 0` and matching-VSync `-dd-vsync 1` are for bounded A/B measurement, not defaults. Check actual FPS; lowering resolution is optional and does not move the court/camera gameplay layout.

## Verification and laptop checklist

Offline compile/assets/current regressions and UI runtime checks include frame-policy boundary cases, stale timing callback guards, frontend hidden world/restored gameplay camera and original focus/modal/input behavior. Real Cloud performance fixtures passed Create/Join/two creates/Lobby/Ready->Preparing3s->Playing/forfeit/cleanup; same-PC scripted, not physical GUI.

Retained FAIL evidence: hidden-render baseline + barrier race; rendered baseline test's too-early disabled-control press; VSync config that did not cap; initial delivery build wrong regression method name; first rejoin regression diagnostic-flag failure. In that rejoin fixture, SDK returned a membership handle after failed transport. Existing awaited Leave succeeded/memberfalse/networkstopped, but LastFailedJoinMembershipReconciled only marked the orphan-handle route. The final source adds ONLY flag/log after the existing successful returned-handle Leave service ACK; no cleanup ordering/API/transport mutation changed. Repetition and recovery results are appended after actual execution.

Laptop GUI checklist (one screen):

1. Copy the COMPLETE new build. F8 on; wait5s, record Main, PLAY, Lobby and Playing for15-20s each. Note resolution/quality, Task Manager game-process GPU3D/CPU, AC/battery state and whether game is foreground. Measure temperature only if a real sensor/tool is available; do not infer degrees from feeling hot.
2. Create first after launch, Leave and Create again3 times. Keep logs/CSV for quick AND slow cases. Report operation attempt/phase where time accumulated; do not confuse provisioning wait with frozen UI or pre-create a room.
3. Create/Join/Cancel, guest Leave/rejoin same code both directions, new room, both Ready->3s Playing. Check logo/layout and text/menu focus. Prior user GUI Wi-Fi/hotspot PASS remains separate from this optimized build retest.
4. TEST reconnect6s both authority/guest; expect original15s deadline and3s resume countdown. Timeout then new room; no old task/body/state. These TEST buttons are not real outage/kill evidence.
5. Compare same build at1280x720Low if still heavy. A GPU-bound Intel620 below60FPS will not be relieved by cap alone; compare resolution/render preset. Keep gameplay/physics/network settings unchanged. Save both profiles' logs and CSVs, and screenshots of measured HUD + Task Manager.

No direct Intel620/two-machine optimized-build GUI, physical hold/release input, hotspot outage, thermal measurements or hardware latency validation was performed by the agent.

## Additional observed failures during final regression

regression-rejoin reached four immediate rejoin passes across both creator roles, then failed its expected-failure assertion because the successful returned-handle cleanup ACK was not represented in the diagnostic flag. Original logs show session API returned a handle despite stopped transport; existing Leave completed and final memberfalse/Disconnected/no driver. Only ACK observability was corrected, not the cleanup operations.

regression-rejoin-ack reached four rejoin passes, then a new Create took319.3s and failed Unknown before ANY SDK-configuration/native driver startup. FAIL retained. Installed DaHandler.cs wraps DistributedAuthorityServiceException from CreateSessionForLobbyIdAsync / JoinSessionForLobbyIdAsync / JoinAllocationAsync as this message; WrappedDistributedAuthorityService includes Lobby polling for Relay join code and a default315s wait (corrected against the installed source on15 Oct). This source audit narrows to DA provisioning, but current failure lacked inner code, so exact polling/HTTP failure is NOT claimed. New error-kind logging uses only public RequestFailedException code and exception type chain, no message/header/body/token/identity; internal DA exception type was not exposed and the initial compile FAIL for a direct reference is retained, corrected to public base API. No SDK timeout/retry changed.

regression-frontend verified both Cancel paths, Create/Join/cards/Copy and guest Leave/rejoin, then timed out waiting for Preparing with authoritative readyTrue/False. Display polling had also throttled action enabled-state; logical readiness could become true before the UI control refreshed, so a scripted press on the still-disabled guest Ready was ignored. Final source keeps cached action controls immediate while throttling only display/card work. This performance-regression FAIL remains retained and must not be counted as a full PASS; rerun results follow after execution.

## Delivered verification (completed execution)

- delivery-build-final.log: compile, current asset/offline regressions, refresh-rate boundaries, stale timing callbacks, safe error-type/code serialization and installed SDK bridge validation PASS.
- regression-ui: native runtime visual tree/focus/modal/input scripted assertions PASS, including covered Main camera and restored gameplay camera. Headless/scripted, not physical clicks.
- regression-lifecycle: BOTH processes exit0, real Auth/MPS/NGO/DA on one PC: injected startup failure -> cleanup -> Retry, TEST recovery each direction with held HP/ball clocks/snapshot and3s countdown, timeout15 -> terminal -> new room2/2 PASS. No actual outage/kill or laptop proof.
- regression-frontend-ready: BOTH exit0 through actual M6a UI events: Create/Join/cards/YOU/Copy, guest Leave/rejoin SAME room, both Ready ->3s Preparing ->Playing and whole-match forfeit cleanup PASS. Explicit opt-in fixture skip-cancel used here to isolate the Ready regression; do not claim this run tested Cancel. Both cancellation paths were separately reached/checked in regression-frontend and regression-frontend-controls before their subsequent unrelated failures.
- final-menu-rendered: visible actual final Windows Main measured60FPS (stable5s rows), fixed50/s; no services/Auth/allocation. Approximately3.7KiB observed GC/frame and8-10 draws/frame with the updated readable observer. No temperature reading.
- delivered-smoke: actual delivered executable exits0, four native UI Toolkit captures generated; Play capture inspected. Hidden/batch smoke has no usable GPU timings and is not a GPU/physical-GUI/network PASS. Identity and complete build hash verification in delivery-receipt.json.

Final buildGUID: f502ab7e859c42168d81b22661aa7cee; runtime assemblySHA256: 7cf19bcb1cde2b823a320398f41535e25e9d1557e06c681fa7624890d8a130d5. This exact build includes immediate cached action controls and the diagnostic ACK flag/error-kind follow-ups. Perf policies match the measured1080/720 runs; the observer label is now readable/pickingIgnore on the frontend. No phone/laptop optimized-build manual GUI result supplied yet. All original GUI/fixture/compile/Cloud FAILs remain.


Final two-room repetition, regression-rejoin-final-short: both processes exit0, BOTH creator/guest directions, two immediate same-room rejoins total, new-room handoff and one injected startup failure -> exact cleanup -> explicit Retry PASS. Real Cloud same-PC SCRIPTED; no laptop/physical GUI/outage proof. This does not erase the longer four-room attempt's319s provisioning FAIL. All build/hash/identity/scope details are in Logs/M6a-performance/delivery-receipt.json. Current delivery: Builds/M6aWindows/DodgeDislodge.exe.


## Create investigation follow-up -15 October2026

User manually reports laptop GPU~80% (previous~98%), less perceived heat and successful Leave/rejoin on Wi-Fi/hotspot; no temperature measured. Further audit found the319s FAIL stack at SDK PollLobbyForJoinCodeAsync line200; confirmed installed poll budget315s. New real Cloud scripted Create40.023s spent~33.133s in15 polls:6.011s calls plus27.122s SDK gaps; after Leave6.549s, after Cancel6.433s. Backend reason for unavailable Relay code remains unknown. No game timeout/retry fix was justified. Default bounded per-Create SDK timing, preserved FAIL, cancellation results, final build and laptop checklist: [m6a-create-timing.md](m6a-create-timing.md). This supersedes the earlier exact-stage-unknown statement, but does not turn the historical FAIL into PASS.
