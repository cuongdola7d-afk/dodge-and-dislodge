# Male locomotion v001 — trial, 2026-10-18

## Scope and baseline

The user accepted the HIGH first-wall fix in a play test. This task preserves ball physics/damage, collider dimensions, approved stationary crouch and restored ThrowReady. NeutralToThrowReady is preparation only, not ball release. No animation events gate gameplay.

Baseline copies and SHA256: `_art_staging/MaleLocomotion_v001/baseline.json`; original rig: `DD_RoundAthlete_Male_Rig_v011_CrouchFlow.blend`. New working rig: `_art_staging/MaleLocomotion_v001/DD_RoundAthlete_Male_Rig_v012_LocomotionTrial.blend`. Original Actions are retained and curve signatures checked. New clips do not change rest pose, weights or geometry.

| Parameter | Baseline | Trial |
|---|---:|---:|
| Base speed | 4.5 m/s | 4.5 m/s |
| Sprint speed | 7 m/s | 7 m/s |
| Crouch speed | 2.2 m/s | 2.2 m/s |
| Jump duration | 1 s | 0.7 s |
| Jump height | 1.4 m | 1.4 m |
| Dash distance / time / cooldown | 2.5 m / 0.15 s / 3 s | unchanged |
| Capsule standing / crouch | 1.8 m / 0.8 m | unchanged |

Only the actual M4c movement asset used by M6b changes jump duration. `MovementSettings_Baseline_HIGH_v001.asset` retains the old configuration. To compare only jump timing, set M4c JumpSeconds back to 1; do not replace the whole prefab or revert unrelated HIGH work.

## Gameplay changes and checks

`M1MovementRules` blocks starting dash when Ctrl is held, retained crouch intent exists, phase is not Standing, or crouch progress remains nonzero. Sprint/crouch speed selection also respects Exiting until fully standing. This is in simulation rules, not merely presentation. Ctrl does not cancel an already running dash/jump. Jump from crouch remains allowed.

Pure checks passed: same-frame crouch/dash, rapid release/repress, fully-standing re-enable, ongoing dash preservation, jump apex/landing, pause and snapshot roundtrip. Existing M1, crouch, M4b and HIGH regressions passed. LOW sweep still intersects the dash capsule; no immunity added.

At base speed the jump travels 3.15 m instead of 4.5 m. For a stationary aligned LOW sphere with center 0.45 m and radius 0.15 m, the geometric clearance window falls from 0.755929 s to 0.529150 s. This reference calculation is not a guarantee for every moving LOW trajectory.

## Animation and import

17 new clips: Walk, Run, Crouch and Dash each in Forward/Backward/Left/Right, plus Jump. Blender rig has 20 export bones. Imported character retains 89,608 triangles, 9 material/submesh slots, 2 visible SkinnedMeshRenderers and 4 selectable hair options. Import validation passed. Animation-only FBXs copy the existing Generic Avatar, preserve hierarchy, disable compression/root motion and export one explicit action each.

`M1CharacterVisual` extends the same manual PlayableGraph. Aim-space direction chooses clips without rotating the gameplay root. Cycle phase advances from horizontal snapshot velocity and authored stride. Base 4.5 m/s uses the jogging gait; sprint uses the same gait at higher cadence. Lower speeds blend walk/jog. Forward run reference speed is 5 m/s; lateral is 4.4 m/s. Crouch reference is 1.6667 m/s. Jump and dash sample captured gameplay elapsed/duration independently of gait rate. Pause uses the existing snapshot clock. Stationary crouch still samples the approved pose-space directly; cloth corrective and all inactive-hair update flags remain.

The short original legs constrain stride. New lateral gait lowers the hips modestly and uses shorter lateral running steps rather than scaling bones. Authored samples check leg reach, foot floor clearance and stationary Root. Blended transitions and diagonals still require visual review; numeric authoring checks alone are insufficient.

## Evidence status

Blender authoring/export and Unity import passed. Native player Play Mode passed in a separate validation project using shared gameplay Assets, real NGO/UTP localhost peers, simulated Auth/Lobby metadata and scripted input. It does not capture the user's keyboard/mouse. No two-PC/Relay or human acceptance is claimed.

Working evidence: `_art_staging/MaleLocomotion_v001/animation_audit.json`, `import.log`, `import_audit.json`, `locomotion_gameplay_checks.txt`, `native3.log`, `locomotion_native_results.txt`, `Runtime/frames.jsonl`.

### Completed delivery

- Windows trial: `Dodge&Dislodge/Builds/M6bWindows_20261018_Locomotion_v001/DodgeDislodge.exe`, build GUID `116a5e9263e340f7ad3794eabd4ce479`. Copy the **entire folder**, using the same build on both machines. The previous HIGH build is retained.
- Blender: `F:/Dodge&Dislodge/DodgeDislodge_Art/Blender/DD_RoundAthlete_Male_Rig_v012_LocomotionTrial.blend`.
- 17 animation FBXs: Art `Exports/MaleLocomotion_v012`; Unity imports: `Assets/Art/Characters/RoundAthleteMale/Locomotion_v012`.
- Videos: Art `Previews/Review/Male_Locomotion_v001_Unity`: `Unity_Male_Locomotion_v001_Owner_Gameplay.mp4` (28.16 s), `Owner_Side.mp4` (38.90 s), `Reader_Side.mp4` (2.23 s), with the same full prefix. Timing uses recorded realtime timestamps at 24 fps, repeating source frames when necessary; no slow-motion/timeScale trick. HUD includes velocity and jump/dash state.

Native cases passed: four directions at base/sprint/crouch speeds, stationary/forward/strafe jump, four dash directions, moving crouch reversal, actual LOW hit into ragdoll and generation recovery, heartbeat pause/resume, remote-reader crouch/presentation. In 1,354 captured samples: no animated Root translation/scale, no root motion, no cosmetic collider; maximum hair-to-Head local error 0.000001116 m. Root carries a constant imported axis-conversion rotation, not gameplay rotation animation.

The first capture aborted when checking peer presentation immediately after stopping movement, before smoothing/LateUpdate settled. The fixture now waits 0.3 s after stop before that assertion; runtime smoothing was not disabled or changed. The original failed capture/log is retained separately (`Runtime_FirstTimingFailure`, `first_capture_timing_failure.txt`). The second run passed (`native2.log`); its capture is archived as `Runtime_Pass_BoundaryLimited` because one backward run reached the court edge early. The final capture passed (`native3.log`) using direction-specific starting positions and longer base-speed segments, without changing runtime/build code.

Viewed Blender pose sequences and Unity side capture for walk/run/crouch/jump. This is a reviewable trial, not animation acceptance. The original low crouch silhouette hides much of the thighs; directional blending and stopping can still slide feet because there is no persistent world-space foot-lock IK. Numeric reach/floor assertions apply to authored samples, not every possible runtime blend. No claim of exhaustive collision-free hands/cloth is made. Jump starts immediately with gameplay and has no pre-jump control delay. The trial checks a LOW capsule sweep during dash in pure logic; the native damage/recovery recording uses a crouched LOW target, not a separately timed live dash hit. Human feel and two-machine online acceptance remain open.

### Changed files in this task

Runtime: `M1MovementRules.cs`, `M1CharacterVisual.cs`, M4c `MovementSettings.asset`, `M1Player.prefab`, new animation assets. Editor evidence: `MaleLocomotionChecks.cs`, `MaleLocomotionImport.cs`, `MaleLocomotionNativeChecks.cs`, fixture routing in `M1MaleGameplayChecks.cs`, corrected dash expectation in `M1CrouchRegressionChecks.cs`, speed/progress telemetry in `M1GameplayTrialCapture.cs` (Editor-only). Existing ball/HIGH changes from the prior task are preserved, not new locomotion edits. URP assets touched by build preprocessing were restored from exact pre-build copies.

For full presentation rollback, baseline `M1CharacterVisual.cs` and `M1Player.prefab` copies are in the baseline directory. Restore only those deliberately; do not revert unrelated workspace changes. There is no second Animator controller or preview adapter attached.

## Dedicated dash review

Art `Previews/Review/Male_Dash_Closeup_v001` contains:

- `Dash_Closeup_Slow_0p2x.mp4`: four existing dash actions, 60 fps Blender preview, slowed to 0.2x (6.2 s including holds).
- `Dash_Closeup_RealTime.mp4`: same actions mapped to 0.15 s per dash (3.8 s including holds).
- `Dash_Unity_RealTime_Repeat3_Owner_Side.mp4`: isolated actual Unity dash segment, repeated three times at original speed. The original capture only contains 2–3 active-dash frames per direction; repetition does not add temporal detail.

Blender previews use a fixed camera and grid, with a render-only 2.5 m translation to show direction. This is explicitly labeled; it is not root motion added to the export or a fresh Unity execution. Original rig/actions/gameplay/build are unchanged. The pose change in the current dash is modest, which explains why it was hard to see in the earlier montage. These clips are for reviewing that existing motion, not evidence that a stronger dash animation or VFX has been implemented. Videos were decoded and preview frames inspected.
