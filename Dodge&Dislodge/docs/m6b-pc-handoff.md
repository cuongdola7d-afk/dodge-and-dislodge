# M6b laptop → Unity PC handoff

> **PC update 2026-10-17:** Unity compile/import, separate Play Mode regression, real Windows render fixtures at720p/1080p and two-process same-PC Cloud scripted UI checks have now passed. Full M6bWindows build delivered. Read [PC verification, build GUID and launch instructions](m6b-pc-verification-20261017.md) for evidence, fixes and remaining physical GUI/two-machine checks. The laptop-only status below is historical, not the current build status.


Sync source **now, before import/build/render verification**, including all new `.meta` files and the eight reference PNGs at `Dodge&Dislodge/docs/art-reference/m6b` relative to repository root. The agent has not run Git. Suggested commit message: `feat(m6b): add match HUD, results, menu and recovery UI Toolkit flow`. If references are ignored/untracked, transfer them explicitly to that same relative path; do not create another reference folder.

On PC use existing Unity6000.6.5f1; no package upgrade. Open this project, allow import, resolve compile/import failures within M6b scope. Menu `Dodge & Dislodge > M6b > Prepare scene` creates/binds `Assets/Scenes/M6bFrontend.unity` through Unity. The scene was deliberately not fabricated on the laptop. Save new scene/meta and any importer-generated metadata so the resulting source is reproducible.

`Run offline checks` runs existing related checks plus the M6b priority/charge-fence scenarios. Use [m6b-testing.md](m6b-testing.md) for rendering and runtime validation. `Build Windows` produces the complete `Builds/M6bWindows` player, with a success-only build marker. Alternatively, with this project closed in Unity, from repository root:

```powershell
& '.\Dodge&Dislodge\scripts\Build-M6bWindows.ps1' -UnityPath 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
```

Replace UnityPath with the existing PC installation (for example `F:\Unity\6000.6.5f1\Editor\Unity.exe`). The script does not install anything. It runs checks/build and archives the entire player folder; build success does not substitute for render/GUI checks. Keep logs under `Logs/M6b` and screenshots/evidence in a dated folder. Transfer/extract the **whole ZIP** onto laptop, not just the exe. Leave the old M6a build separate. Compare ZIP SHA256 and inspect M6b-build.txt, scene/build log and `[M6b] Match presentation initialized` in the new player log.

Normal laptop launch, after obtaining the new complete build:

```powershell
$player = 'E:\M6bWindows\DodgeDislodge.exe'
$playerLog = Join-Path $env:USERPROFILE 'Documents\M6b-player.log'
Start-Process -FilePath $player -ArgumentList @('-logFile', ('"' + $playerLog + '"'))
```

Use the existing profile if your usual launcher specifies one; keep identities unchanged. **Do not pass `-dd-join-timeout-ms`, even4000**, because presence of that flag intentionally enables diagnostic Ready/Playing locks. Do not mix diagnostic peers into a normal match. Use M6bFrontend on the Editor PC as well.

## Prompt for Codex on PC

> Continue M6b implementation verification for Dodge & Dislodge. Read docs/m6b-progress.md, docs/m6b-testing.md and docs/m6b-pc-handoff.md. Laptop work is source-only: do not assume it compiled, rendered, passed Unity checks or produced a player. Locate the project and existing Unity6000.6.5f1 installation. Inspect all eight references in the existing project-relative docs/art-reference/m6b; keep them there. Import source/metas, fix M6b compile/import errors, run DodgeDislodge.Editor.M6bProjectTools.Prepare to copy/bind the separate M6bFrontend scene using Unity serialization, and run RunChecks. Preserve M6a and gameplay,60FPS,3s countdown,15s recovery, current4s/fresh4×1000ms network policy and Cancel/cleanup. No transport/allocation/polling/timeout, Authentication identity, package, Cloud/billing, matchmaking/model/cosmetic changes. Create latency and JoinA/B investigations stay paused. Do not use Git unless I explicitly authorize it.
>
> Verify actual UI Toolkit rendering against the eight mockups at1280×720 and1920×1080. Capture views and fix clipping, missing glyphs, focus/modal traps and camera restoration without redesigning the layout. Check local versus authoritative result/recovery/rematch semantics and all input-release/charge cases in m6b-testing.md. Existing scripted/fixture checks must be labeled as such, not two-PC GUI acceptance. Verify default launch has no diagnostic Ready/Playing lock. Build the complete M6bWindows through BuildVerified (or scripts/Build-M6bWindows.ps1), inspect its success log/marker, archive all player files, provide ZIP hash and exact laptop launch instructions. Update the docs with tests actually run, errors/fixes, remaining GUI cases and artifact paths. Do not claim a pass that was not observed. Hand me the short GUI two-PC checklist after the new executable exists; no repeat JoinA/B or Create-latency request.
