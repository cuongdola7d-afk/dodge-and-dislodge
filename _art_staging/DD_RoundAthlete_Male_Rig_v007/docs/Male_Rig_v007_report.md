# Male Rig v007 — throw glove fix and walk preview

Source preserved: F:\Dodge&Dislodge\DodgeDislodge_Art\Blender\DD_RoundAthlete_Male_Rig_v006.blend
Source SHA-256: e4557d6f2f4f8118f02d46703bdde1f192ac9283ce6975c471687e2b1be69dc8
Main scene: DD_RoundAthlete_Male_Rig_v007
Static pose Action: DD_Rig_TestPoses_v007_ONLY (Neutral 1, Crouch 25, ThrowReady 49, Step 73).

Fixed the anatomical right glove thumb orientation in ThrowReady. The character has a stylized mitten/thumb, not articulated index-finger geometry. No mesh, weight, rest pose, material, body proportion or hierarchy change on the export character. Rotated ForeArm.R and Hand.R axially (100 and 135 degrees relative to source pose) to turn the thumb to the side/upper edge of the glove. Elbow/wrist joint positions and all other bones in ThrowReady remain as approved. Ball remains an excluded preview prop following the right hand.

Created DD_Test_NeutralToThrowReady_v007 as a copy of the old transition, gradually applying this correction through frames 1–49. Source v002 Action is unchanged. Crouch v006, Neutral and Step evaluated vertices match source exactly (0 m error). Step remains a static test, not a walk clip.

Export character remains 27 meshes, 20 bones, 89,608 evaluated triangles, max 2 influences/vertex, 0 unweighted vertices. Main Action Root remains fixed with scale 1. Original model and rig Actions are preserved in this file and source blend is unchanged.

## Walking video

Separate preview scene DD_PREVIEW_ONLY_WalkAcross_v007 contains one linked-data copy of the character, not another character to export. DD_TEST_WalkInPlace_v007_NOT_GAMEPLAY supplies alternating steps, foot lift, slight vertical/side body motion and arm swing. 97 frames at 24 fps (about 4 s), three gait cycles. Character travels 1.8 m at 0.45 m/s via DD_PREVIEW_ONLY_Travel_NO_EXPORT and its separate translation Action. Bone Root stays fixed in the gait Action. This preview translation is not Unity root motion.

To inspect the walk in Blender: switch Scene to DD_PREVIEW_ONLY_WalkAcross_v007, play frames 1–97. Main character stays in the main scene. All preview-scene objects/collections and travel Action are excluded from character export. Walk Action is a review draft excluded from the default export Action list.

Verified all 97 walking frames: planted sole at ground within 0.000000078 m, max planted foot drift between adjacent stance frames 0.000000427 m; no intersections detected for tested leg/body/shorts/hem, feet/shorts, leg/leg or hand/thumb/body/shorts pairs. Gait uses modest short steps and flat foot contact; no detailed heel/toe roll, start/stop, turn or foot-controller system yet. This is a Blender demo for review, not finalized gameplay locomotion, and has not been tested in Unity.

Video outputs: Male_Rig_v007_WalkAcross_Demo.mp4 and Male_Rig_v007_NeutralToThrowReady.mp4. PNGs show ThrowReady Front/Side/ThreeQuarter, HandDetail and a walk poster. Newly rendered review media is pending user approval. No Unity files, collider, release point, rig rest pose or existing approved crouch changed.
