# M6b progress — 2026-10-16

> **PC update 2026-10-17:** Unity compile/import, separate Play Mode regression, real Windows render fixtures at720p/1080p and two-process same-PC Cloud scripted UI checks have now passed. Full M6bWindows build delivered. Read [PC verification, build GUID and launch instructions](m6b-pc-verification-20261017.md) for evidence, fixes and remaining physical GUI/two-machine checks. The laptop-only status below is historical, not the current build status.


Implemented source and assets on the laptop without Unity. **Not compiled, imported in Unity, rendered, Unity-regression-tested or built here. No new executable exists from this work.** PC steps: [m6b-pc-handoff.md](m6b-pc-handoff.md). Acceptance: [m6b-testing.md](m6b-testing.md).

## References actually inspected

Actual workspace path: `D:/Project của Vs/dodge-and-dislodge/Dodge&Dislodge/docs/art-reference/m6b`. Project-relative path: `docs/art-reference/m6b`. All eight PNG files exist, each 1672×941, and were opened individually before implementation:

- `gameplay-hud.png`
- `round-end.png`
- `match-end.png`
- `pause-menu.png`
- `leave-confirmation.png`
- `reconnecting.png`
- `resume-countdown.png`
- `connection-lost.png`

No README in that directory. No missing image. References remain in place; no duplicate reference folder and no mockup used as a runtime background. Existing court, placeholder characters, M6a portraits and ball icon remain. Temporary utility/result glyphs use UI text; replace only if Unity reveals a missing font glyph. The overlay uses a translucent scrim, not an expensive runtime blur. These are implementation choices requiring visual review against the references, not a claim of pixel-perfect rendering.

## Delivered source

- `Assets/M6b/UI/Match.uxml` / `Match.uss`: real UI Toolkit layout. Top-corner player cards/hearts, central score/round/clock/shrink, local Q/E/stamina/dash bottom-left, ball context bottom-center, projected charge near local feet, Esc bottom-right. Central cream/navy cards implement all referenced overlays. Shared M6a 1920×1080 panel scaling targets 1280×720 too; actual layout still needs render verification.
- `Assets/Scripts/M6b/M6bMatchUi.cs`: binds one visual tree, caches element references, updates displayed values at 20Hz and projected charge each frame. No tree reconstruction per frame. HUD has no opposing inventory, auth IDs, network diagnostics or test buttons. Every action rechecks current state; Leave uses the controller's existing async lifecycle and a duplicate-click guard. Settings reuses master volume and the M6a preference key; no fake settings action.
- `M6bPresentation.cs`: pure view selection, result labels and formatting. It does not advance phase, award score, declare a winner, set a recovery deadline or change a rematch mask.
- `M6bInputFence.cs`: holds the existing ExternalUiBlocksInput gate until old action keys/buttons are released, consuming the neutral release frame. M2 receives the blocked frame and runs its existing charge-cancel/ChargeStop flow. M4b preview and hotkeys use their existing cancellation/gates. Menu does not touch Time.timeScale.
- `Assets/Editor/M6bProjectTools.cs`: Unity-owned scene copy/import/binding/validation and full `Builds/M6bWindows` build. Creates `Assets/Scenes/M6bFrontend.unity` from M6a on PC, preserving gameplay objects. No scene/prefab YAML or guessed serialized object references were written on laptop.
- `M6bPresentationChecks.cs`: offline C# scenarios for concurrent view priorities, no inferred winner, local/peer rematch distinction, frozen phase clocks, and the real M2 charge state across menu/focus fences. Prepared, **not executed**.
- `scripts/Build-M6bWindows.ps1`: invokes an existing Unity install, checks the success log, archives the entire player folder and prints its SHA256. No Unity install, Git or Cloud operation.

New files/folders have `.meta` files following existing project importer formats, with unique newly generated GUIDs. The new scene's `.meta` and object references must come from Unity on PC.

## Small existing-source integration changes

M6aFrontend retains gameplay during detached recovery/terminal UI, exposes the existing Play navigation after cleanup, and refreshes its volume slider from the shared setting. M6aPerformance also installs in M6bFrontend; target60, VSync policy and covered-world optimization remain unchanged. Gameplay restores the camera via the existing SetCoveredWorld(false).

M0aSessionController gains presentation ownership/read-only quit-confirmation access. M6b uses ExternalUiBlocksInput; the hidden IMGUI menu is ignored only while M6b owns the overlay. Prototype OnGUI methods early-return in that mode; M0dArena delegates UI hit-testing to actual M6b bounds, so invisible legacy panel rectangles cannot swallow court input. Existing close-window confirmation is routed to the new modal and still uses RequestUiLeaveAsync before quitting.

M0cSessionRecovery exposes existing deadline/frozen clocks read-only. No recovery algorithm changed. M0bMatchRules.MaximumHp centralizes the existing value3 for initial/reset/healing and UI; M4a/M4b use that same constant. No numeric gameplay change. MaximumRounds, phase timers, utility parameters, ball ownership/control/pickup budgets all come from existing rules/snapshots.

## State and timing contract

Priority: in-flight cleanup → sealed authoritative match result → terminal without result → explicit leave confirmation → local/shared recovery → local Settings/Menu → Preparing/RoundEnd/HUD. A phase/round/room/epoch change discards stale modal state. Cancelling leave returns to gameplay, or the recovery overlay if recovery still owns the pause. Match result action uses RequestRematch; confirmation count comes from RematchMask and present peers, matching the existing rule that permits return to Lobby when remaining present players have confirmed. It does not assume an absent peer must confirm.

Local recovery reads ReconnectDeadline minus Recovery.Now. The other side reads the shared snapshot Deadline. Resume uses snapshot ResumeAt minus the same gameplay timeline; no local countdown is started. Predicted pause without a published deadline displays synchronization text rather than inventing a budget. Frozen match/round/utility clocks remain frozen. Terminal without Loop.Sealed never displays a guessed Victory/Defeat. Last-known names/snapshot are presentation caches only, cleared on room change and successful leave; no cached value is written to gameplay.

OnDisable removes all button/event callbacks, releases presentation ownership, blurs focus and invalidates async UI continuations. Tab cannot target HUD controls behind an overlay. Pointer hit-testing happens before gameplay Update as well as event-time fences. Physical mouse/keyboard ordering and focus transitions still require Unity verification.

## Verification performed on laptop

`python scripts/Validate-M6bSource.py` passed: UXML parsing, 55 unique named elements, 51 runtime element links including generated names, typed buttons/slider, stylesheet path, metadata for 7 files + 3 folders, no new GUID collision, lexical delimiter scan, all eight PNG signatures/dimensions. Initial checker mistakenly treated the `dot-` concatenation prefix as a full ID; the checker was corrected and rerun. These are source/asset checks, not C# type checking or runtime assertions.

PowerShell AST parsing passed for the build script and both handoff command blocks. None of those commands were executed. Full import, C# API compatibility, USS support, font glyphs, clipping, responsive focus layout, two-peer state transitions, actual 60 FPS and gameplay regressions remain unconfirmed without Unity.

## Preserved scope

The accepted earlier evidence remains 21 GUI Join/Leave/rejoin successes in the existing4s configuration; it does not establish complete elimination of the intermittent issue. Create latency and Join4/12 A/B investigations remain paused. No transport/allocation/polling/timeout changes, no identity workaround, package change, PackageCache edit, Cloud/billing change, matchmaking, model or cosmetics. Cancel/cleanup fixes are retained. Normal launch has no diagnostic flag; Ready/Playing remains available under normal readiness rules. Do not use the old A/B launch commands for M6b gameplay.

Suggested commit message (not executed): `feat(m6b): add match HUD, results, menu and recovery UI Toolkit flow`
