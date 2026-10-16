from pathlib import Path
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v007')
exec(compile((BASE/'audit.py').read_text(),'audit.py','exec'))
rig=bpy.data.objects['DD_Armature'];main=bpy.data.actions['DD_Rig_TestPoses_v007_ONLY'];rig.animation_data.action=main
scene=bpy.context.scene;scene.name='DD_RoundAthlete_Male_Rig_v007'
scene.frame_set(49)
for view,loc in [('Front',(0,-6,1.10)),('Side',(-6,0,1.10)),('ThreeQuarter',(-3.8,-6,2.4))]:
    scene.camera.location=loc;scene.camera.rotation_euler=(Vector((0,0,1.02))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=2.8
    scene.render.resolution_x=1024;scene.render.resolution_y=1024;scene.render.filepath=str(BASE/'Previews'/f'Male_Rig_v007_ThrowReady_{view}.png');bpy.ops.render.render(write_still=True)
scene.camera.rotation_euler=(Vector((-.83,.48,1.08))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=.72
scene.render.filepath=str(BASE/'Previews/Male_Rig_v007_ThrowReady_HandDetail.png');bpy.ops.render.render(write_still=True)
walk=bpy.data.scenes['DD_PREVIEW_ONLY_WalkAcross_v007'];walk.frame_set(49);walk.render.filepath=str(BASE/'Previews/Male_Rig_v007_WalkAcross_Poster.png');bpy.ops.render.render(scene=walk.name,write_still=True)
walk.frame_set(1)
readme=f'''# Male Rig v007 — throw glove fix and walk preview

Source preserved: {source['source']}
Source SHA-256: {source['source_hash']}
Main scene: DD_RoundAthlete_Male_Rig_v007
Static pose Action: DD_Rig_TestPoses_v007_ONLY (Neutral 1, Crouch 25, ThrowReady 49, Step 73).

Fixed the anatomical right glove thumb orientation in ThrowReady. The character has a stylized mitten/thumb, not articulated index-finger geometry. No mesh, weight, rest pose, material, body proportion or hierarchy change on the export character. Rotated ForeArm.R and Hand.R axially (100 and 135 degrees relative to source pose) to turn the thumb to the side/upper edge of the glove. Elbow/wrist joint positions and all other bones in ThrowReady remain as approved. Ball remains an excluded preview prop following the right hand.

Created DD_Test_NeutralToThrowReady_v007 as a copy of the old transition, gradually applying this correction through frames 1–49. Source v002 Action is unchanged. Crouch v006, Neutral and Step evaluated vertices match source exactly (0 m error). Step remains a static test, not a walk clip.

Export character remains 27 meshes, 20 bones, 89,608 evaluated triangles, max 2 influences/vertex, 0 unweighted vertices. Main Action Root remains fixed with scale 1. Original model and rig Actions are preserved in this file and source blend is unchanged.

## Walking video

Separate preview scene DD_PREVIEW_ONLY_WalkAcross_v007 contains one linked-data copy of the character, not another character to export. DD_TEST_WalkInPlace_v007_NOT_GAMEPLAY supplies alternating steps, foot lift, slight vertical/side body motion and arm swing. 97 frames at 24 fps (about 4 s), three gait cycles. Character travels 1.8 m at 0.45 m/s via DD_PREVIEW_ONLY_Travel_NO_EXPORT and its separate translation Action. Bone Root stays fixed in the gait Action. This preview translation is not Unity root motion.

To inspect the walk in Blender: switch Scene to DD_PREVIEW_ONLY_WalkAcross_v007, play frames 1–97. Main character stays in the main scene. All preview-scene objects/collections and travel Action are excluded from character export. Walk Action is a review draft excluded from the default export Action list.

Verified all 97 walking frames: planted sole at ground within {report['walk']['max_stance_sole_z_error_m']:.9f} m, max planted foot drift between adjacent stance frames {report['walk']['max_plant_frame_drift_m']:.9f} m; no intersections detected for tested leg/body/shorts/hem, feet/shorts, leg/leg or hand/thumb/body/shorts pairs. Gait uses modest short steps and flat foot contact; no detailed heel/toe roll, start/stop, turn or foot-controller system yet. This is a Blender demo for review, not finalized gameplay locomotion, and has not been tested in Unity.

Video outputs: Male_Rig_v007_WalkAcross_Demo.mp4 and Male_Rig_v007_NeutralToThrowReady.mp4. PNGs show ThrowReady Front/Side/ThreeQuarter, HandDetail and a walk poster. Newly rendered review media is pending user approval. No Unity files, collider, release point, rig rest pose or existing approved crouch changed.
'''
(BASE/'docs/Male_Rig_v007_report.md').write_text(readme,encoding='utf-8')
manifest=json.loads(bpy.data.texts['DD_EXPORT_MANIFEST'].as_string())
manifest['export_scene']='DD_RoundAthlete_Male_Rig_v007';manifest['export_actions']=[main.name,'DD_Test_NeutralToThrowReady_v007'];manifest['static_crouch_frame']=25
manifest['excluded_scene']='DD_PREVIEW_ONLY_WalkAcross_v007';manifest['excluded_walk_action']='DD_TEST_WalkInPlace_v007_NOT_GAMEPLAY';manifest['excluded_action_note']='Walk and preview-travel Actions are review drafts, not default character export; historical Actions unchanged.'
(BASE/'docs/Male_Rig_v007_export_manifest.json').write_text(json.dumps(manifest,indent=2))
for name,body in [('DD_RIG_README',readme),('DD_RIG_METRICS',json.dumps(report,indent=2)),('DD_EXPORT_MANIFEST',json.dumps(manifest,indent=2))]:
    t=bpy.data.texts.get(name) or bpy.data.texts.new(name);t.clear();t.write(body)
rig['revision']='Male_Rig_v007';rig['test_action']=main.name;rig['remaining_review']='Throw glove roll fixed; review walking demo in excluded preview scene. Unity untested.'
bpy.data.objects['DD_RoundAthlete_ROOT']['revision']='Male_Rig_v007'
scene.camera.location=(-3.8,-6,2.4);scene.camera.rotation_euler=(Vector((0,0,1.02))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=2.8
scene.render.filepath='//../Previews/Male_Rig_v007_ThrowReady_ThreeQuarter.png';scene.frame_start=1;scene.frame_end=97;scene.frame_set(49)
for o in scene.objects:o.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_Rig_v007.blend'))
print('FINAL_SAVED',bpy.data.filepath)
