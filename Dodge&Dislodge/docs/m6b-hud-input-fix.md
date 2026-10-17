# M6b HUD keyboard focus fix — 2026-10-17

Status: source fix on laptop, not yet compiled or built with Unity. Prior PC
verification/build results do not validate this new change.

User observed HUD visible but WASD unable to move the character, with an orange
focus outline appearing on the Esc button, in Editor and player. Source inspection
found that directional UI navigation can focus that button, after which the HUD's
`uiFocused` condition blocks gameplay input. This is consistent with the report;
the fix still requires physical keyboard/mouse verification.

`M6bMatchUi` now intercepts only directional NavigationMove events at the shared
UIDocument root while the active match screen is HUD. It tells the focus controller
to ignore the event and stops propagation. Tab/Shift+Tab traversal and Enter submit
remain available; menu/settings/result/recovery screens keep normal navigation.
WASD also releases existing HUD focus, including deliberate Tab focus, through the
existing action-release fence. Pointer blocking, charge cancellation, and modal
input blocking remain in place. The callback is removed on disable.

API references: [FocusController.IgnoreEvent](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/UIElements.FocusController.IgnoreEvent.html)
and [NavigationMoveEvent directions](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/uielements/navigationmoveevent/direction).

Laptop validation: `python Dodge&Dislodge/scripts/Validate-M6bSource.py` passes XML
links, metadata/GUID checks and lexical delimiter scanning. This is not C# compilation,
Unity regression, rendering verification or a build.

## Required on Unity PC

1. Import/compile the updated source and run the existing M6b checks. In the actual
   M6b scene, with the pointer over the court, check W/A/S/D and diagonal movement
   immediately after the 3-second countdown. Esc must not acquire an orange focus
   outline from directional movement.
2. Open/close Esc with keyboard and mouse; check Tab/Shift+Tab/Enter access to the
   menu, Settings and Back. While a modal is open, movement must remain blocked.
   On HUD, Tab then WASD must return control without a court click.
3. Check movement after a round transition and Alt+Tab return. Hold a charge,
   open/close the menu, release: no delayed throw or utility action should leak.
4. Build the complete M6bWindows using the existing handoff script and transfer the
   whole player folder/ZIP. Repeat the physical input checks in the new player on
   laptop. The existing executable does not contain this fix. Scripted same-PC
   checks do not substitute for physical GUI checks on two machines.

No networking policy, timeout, Cancel/cleanup, gameplay rules, FPS target or countdown
changes. Create latency and Join A/B investigations remain paused; no repeated
connection investigation is requested by this checklist.
