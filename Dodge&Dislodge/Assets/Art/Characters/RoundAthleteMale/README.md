# Round Athlete male — gameplay visual trial v001

Source: `DodgeDislodge_Art/Blender/DD_RoundAthlete_Male_Rig_v011_CrouchFlow.blend`. Model/Crouch FBX from `Exports/Male_CrouchFlow_v001`; approved Walk/NeutralToThrowReady FBX from `Exports/Male_ExportTrial_v001`. Source Blender files and actions are unchanged.

Bound in `Assets/M1/M1Player.prefab`, the player referenced by M6aFrontend and M6bFrontend. `CharacterVisual` is a unit-scale sibling of the capsule presentation, at feet; it is never under the scaled capsule. Root collider and existing NetworkBehaviours are retained.

`M1CharacterVisual` owns the Animator's only PlayableGraph. Do not add `M1CrouchVisual` or an Animator Controller alongside it. Crouch samples the effective presentation snapshot's progress directly, with the original cloth-only corrective. All cosmetic renderers, including inactive options, get the skinning update flags verified in hair Play Mode v003.

Generic, motion node `Root`, no root motion, file scale enabled, globalScale=1, preserveHierarchy=true, bakeAxisConversion=true, no compression, at most four influences (actual maximum two). No cosmetic collider. Default model: 89,608 triangles, 20 export bones, 9 materials/submeshes, 2 SkinnedMeshRenderers; CurrentHair only. Proxy options remain studies, not finished cosmetics.

Development controls: F6 capsule wire; F7 model/capsule comparison; F9 hair option; F10 hide/re-enable hair. Capsule object stays active according to the existing body lifecycle even when its renderer is hidden. Team materials are applied to the retained capsule and aim marker using the current match slot; character palette stays intact.

Walk playback is nominal 1x, reversed for backward travel. Forward/strafe/sprint speed matching, dedicated crouch movement, jump, dash and release clips are unfinished. NeutralToThrowReady is preparation only, mapped to local charge fraction; the remote Charging boolean provides an approximate entry, not exact replicated charge phase. It never schedules a throw. The existing held-ball anchor is retained and may differ from the posed hand.

Neutral visual height is 2.0 m; full crouch 1.43 m. Gameplay capsule remains 1.8/0.8 m, radius 0.35 m. Cosmetic bounds never expand the hitbox. HIGH may pass through the upper visual without touching the capsule; a fallen HIGH touching the capsule can still damage. No immunity or balance change is part of this trial.

Editor tools: `Dodge & Dislodge > Male trial > Validate main player visual` and `Start local human-input trial`. Start the latter from an idle M6aFrontend/M6bFrontend scene; it uses real local NGO/UTP with offline Auth/Lobby metadata, not Cloud. Stop Play to discard fixture objects. Human input verification is separate from scripted regression results.
