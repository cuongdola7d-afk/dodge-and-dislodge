exec(compile((__import__('pathlib').Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v002')/'pose_tools.py').read_text(encoding='utf-8'),'pose_tools.py','exec'))
main=bpy.data.actions['DD_Rig_TestPoses_v002_ONLY'];rig.animation_data.action=main
for label,frame in [('Neutral',1),('Crouch',25),('ThrowReady',49),('Step',73)]:
    for view in ['Front','Side','ThreeQuarter']:render_view(label,frame,view,1024)
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_Rig_v002.blend'))
print('12 FINAL PNGS SAVED')
