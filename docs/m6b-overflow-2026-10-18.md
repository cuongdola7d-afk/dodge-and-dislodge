# M6b: mixed-build snapshot overflow — 2026-10-18

## Diagnosis

The supplied `G:\Player.log:35` identifies the laptop executable as build GUID
`321b860c7214450fb4badf049f57e457`, running from `E:/M6bWindows`.
This exactly matches the old local `Builds/M6bWindows/M6b-build.txt` artifact
(built 2026-10-16 21:50 UTC / 2026-10-17 04:50 Vietnam).

Inspection of that build's **actual Assembly-CSharp.dll** with Unity.Cecil confirms
`M1MovementSnapshot.Crouched` is a `System.Boolean` field and there is no `Crouch` field.
Its serializer matches the retained `_M3Validation` source shown in the laptop stack.
The current gameplay source replaces this bool with `M1CrouchState`: phase, held,
progress, transition durations and timestamps. This changes the wire layout before
the room/authentication strings and all following fields. Old and new builds cannot
deserialize each other's movement snapshots.

Evidence from the supplied logs:

- Player line 1149: `OverflowException: Reading past the end of the buffer`,
  old `M1MovementSnapshot.NetworkSerialize:21`, while reading FixedString values
  nested in M4b/M0b snapshots. Recovery snapshots fail through the same movement type.
- Editor line 24437: the same exception, current
  `M1MovementSnapshot.NetworkSerialize:37`, while reading primitive movement fields.
- The laptop has connected far enough to receive spawn/snapshot data. This is a
  serialization incompatibility; increasing transport buffers or Relay timeouts
  cannot make these different field layouts compatible.

## Resolution

Build the current saved M6b scene and approved player prefab into a **new** output
folder. Do not regenerate scenes/prefabs, remove crouch transitions, swallow the
exception, change ball physics or modify damage rules.

`Assets/Editor/M6bCurrentBuildTools.cs` adds a build command that validates the saved
scene and runs the existing crouch regression suite (including serialized recovery
round trip), then builds without calling the scene-generation Prepare methods.
The new build manifest records both the actual gameplay DLL hash and relevant
serializer source hashes; an EXE hash alone does not identify gameplay code.

Run via menu: **Dodge & Dislodge > M6b > Build current saved scene (new folder)**.
The output is timestamped; batch mode supports `-dd-build-output` explicitly.
The build refuses to overwrite an existing output folder.

For this repair, output is `Dodge&Dislodge/Builds/M6bWindows_20261018_Crouch`.
Copy the **entire folder** to the laptop into a new folder. Close the old executable
on both machines, launch the new executable (or use the current Editor after it has
compiled), and create a new room. Do not copy only the EXE or merge with an old build.

## Validation and limits

Build log: `_art_staging/M6bOverflowFix/build.log`.
Build **PASS**, Unity 6000.6.5f1. New GUID:
`32e7883d8de14f428af97d7bb9af8d80`.
Actual output DLL SHA256:
`9728dd4823bb7530a3ca61c796f38c2c9b4a613482bb99ec4efec103050a78e4`.
Post-build inspection confirms `M1MovementSnapshot.Crouch` has type
`M1CrouchState`, and `M1CharacterVisual` is present. Crouch regression and saved
M6b asset validation passed in this run.

Build used the existing isolated UnityValidation host with the actual gameplay
Assets junction and installed package sources, preserving the user's open Editor.
The validation host has UnityConnect enabled; cloud project identity and gameplay
settings match the main project. Three previously clean URP assets rewritten by
Unity build preprocessing were restored after completion; no rendering-setting
change is included in this repair.

Build result and hashes are recorded in the output's `M6b-build.txt` only after
successful BuildPipeline completion. Old build remains untouched.

This repair does not add automatic mixed-version rejection: old and new clients
must not be mixed. Earlier same-source NGO/UTP loopback checks are separate evidence;
the supplied failure is a real mixed-source Editor/player session. Successful build
and serialization checks do **not** establish that the new laptop-to-Editor Relay
session has been retested. That requires running the newly copied build on the laptop.
