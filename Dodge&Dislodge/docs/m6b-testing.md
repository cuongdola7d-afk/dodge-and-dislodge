# M6b verification and two-machine checklist

> **PC update 2026-10-17:** Unity compile/import, separate Play Mode regression, real Windows render fixtures at720p/1080p and two-process same-PC Cloud scripted UI checks have now passed. Full M6bWindows build delivered. Read [PC verification, build GUID and launch instructions](m6b-pc-verification-20261017.md) for evidence, fixes and remaining physical GUI/two-machine checks. The laptop-only status below is historical, not the current build status.


Status: laptop source/asset checks only. No Unity compile, regression, render or build result is claimed. Run [PC handoff](m6b-pc-handoff.md) first. Existing M6a executables cannot exercise M6b. Both peers must use the M6b scene/player; mixing the old Editor scene with the new player is not an acceptance test.

## PC offline gates

1. Import with existing Unity6000.6.5f1 and pinned packages. Run `DodgeDislodge.Editor.M6bProjectTools.RunChecks`. It runs the Edit Mode-safe M6a/M1/M2/M4a/b/c and M6b presentation/input checks, then prepares/validates the separate M6b scene. Run M0aOfflinePlayCheck.Run separately for async M0b/native M3 and NGO Play Mode checks. Capture compiler/import/USS errors as failures. Do not call these checks GUI PASS.
2. In Play Mode verify Main/Play/Lobby still work and diagnostic mode is off. Keep existing Cancel/cleanup behavior; no Create-latency or JoinA/B test campaign.
3. Inspect all eight views at 1280×720 and1920×1080 against `docs/art-reference/m6b`. Capture screenshots and check long24-character names, hearts and utility glyphs, widths, labels, safe margins, Tab focus outlines, unavailable controls and portrait/charge placement. No logo outside Main. Check scoreboard and ball remain readable. Main's camera coverage optimization must be undone before Preparing/gameplay; transparent overlays retain the court.
4. Use existing Editor fixtures/probes only where needed to reach rare round/draw/recovery states. Record exact trigger and distinguish simulated/scripted same-PC results from actual two-machine play. Validate GUI input physically; a NavigationSubmitEvent alone cannot prove mouse ordering.
5. Build via BuildVerified/script only after compile/checks succeed; review warnings, include `M6b-build.txt`, entire Data/DLL/player folder and the build log. Measure with the existing opt-in F8 performance observer; target60 is configuration, not proof of measured60FPS.

## Short GUI checklist after the new build is available

- Both peers Ready in the M6b Lobby → Preparing counts from authoritative phase → court renders and player controls work. Verify names/HP, score/round/time, only local inventory, stamina/dash, charge, pickup/hold budgets and danger warning against actual actions.
- Hold a throw → Esc → release → Keep Playing: no late throw. Repeat with alt-tab/focus loss and recovery; hold Q/E/F/Space/Alt across close/resume: no buffered action. Click menu/buttons while holding ball: no simultaneous throw/pickup/utility. Tab/Enter/Esc should remain within the active modal; clicking court clears remaining UI focus. Glue preview cancels when opening menu. Opponent continues while a local menu is open.
- Finish a round and match: opposite clients see correct Won/Lost, draw only when authoritative. Score and next-round timer match. Play Again immediately prevents duplicate requests, then shows authoritative acknowledgment; both remaining peers' confirmation returns to Lobby, new Ready begins a clean match. Test opponent leaving the result screen; no invented rematch requirement.
- Leave Match → cancel returns control; confirm calls forfeit/cleanup once despite repeated clicks. Test close-window confirmation too. During Leaving/Cleaning controls cannot launch overlapping room work. Any cleanup failure shows Retry cleanup; only after safe completion return to Play. One normal post-match rejoin checks old UI handlers/state did not persist, not a resumed Join investigation.
- Exercise recovery for each role: disconnected side Reconnecting, remaining side Waiting for opponent, shared pause, deadline-based remaining time, actual3s ResumeCountdown, old held charge discarded. If terminal without authoritative result, show Connection Lost, never infer winner. If a sealed result arrives, display that result. Cancel & Leave uses confirmation/lifecycle and does not resume from a late callback.
- Check both supported resolutions, screenshot comparison, visible court/ball, no legacy debug panels, and measured frame pacing in gameplay/menu/recovery. Record PASS/FAIL per case and preserve failures/logs. No same-machine scripted run is a two-machine GUI PASS.

Recovery timing remains unchanged: authority's15s budget is anchored to detected missing lease (`SeenAt + LeaseSeconds`), while local recovery reuses the observed deadline or its existing BeginRecovery deadline. UI simply reads these clocks; it does not restart them or promise15s from a new button click.
