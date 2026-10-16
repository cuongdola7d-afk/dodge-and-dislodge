from pathlib import Path
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v007')
exec(compile((BASE/'measure.py').read_text(),'measure.py','exec'))
main=bpy.data.actions['DD_Rig_TestPoses_v007_ONLY']
def roll_matrix(m,degrees):
    q=Quaternion(m.to_3x3().col[1].normalized(),math.radians(degrees))
    return Matrix.Translation(m.translation)@q.to_matrix().to_4x4()@m.to_3x3().to_4x4()
def fix(matrices,amount=1,frame=49):
    for n,angle in [('ForeArm.R',100),('Hand.R',135)]:
        p=rig.pose.bones[n];p.matrix=roll_matrix(matrices[n],angle*amount)
        bpy.context.view_layer.update()
        p.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=p.name)
rig.animation_data.action=main;scene.frame_set(49)
fix({n:Matrix(source['poses']['ThrowReady']['bones'][n]) for n in ['ForeArm.R','Hand.R']})
scene.frame_set(49)
old=bpy.data.actions['DD_Test_NeutralToThrowReady_v002']
new=old.copy();new.name='DD_Test_NeutralToThrowReady_v007';new.use_fake_user=True
for f in range(1,50):
    rig.animation_data.action=old;scene.frame_set(f);bpy.context.view_layer.update()
    matrices={n:rig.pose.bones[n].matrix.copy() for n in ['ForeArm.R','Hand.R']}
    rig.animation_data.action=new;scene.frame_set(f)
    t=(f-1)/48;t=t*t*(3-2*t)
    fix(matrices,t,f)
rig.animation_data.action=main;scene.frame_set(49)
scene.camera.location=(-3.8,-6,2.4)
scene.camera.rotation_euler=(Vector((0,0,1.02))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.ortho_scale=2.8;scene.render.resolution_x=1024;scene.render.resolution_y=1024
scene.render.filepath=str(BASE/'Previews/Male_Rig_v007_ThrowReady_ThreeQuarter.png')
bpy.ops.render.render(write_still=True)
print('THROW_FIXED',measure(True))
