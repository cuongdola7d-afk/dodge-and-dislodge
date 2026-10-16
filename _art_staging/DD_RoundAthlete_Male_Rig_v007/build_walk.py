from pathlib import Path
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v007')
exec(compile((BASE/'rig_math.py').read_text(),'rig_math.py','exec'))
main_scene=scene;main_rig=rig
walk=main_scene.copy();walk.name='DD_PREVIEW_ONLY_WalkAcross_v007'
for c in list(walk.collection.children):walk.collection.children.unlink(c)
for o in list(walk.collection.objects):walk.collection.objects.unlink(o)
col=bpy.data.collections.new('DD_PREVIEW_ONLY_WalkAcross_NO_EXPORT');walk.collection.children.link(col)
col['export']=False;col['purpose']='Separate preview scene; excluded from character export.'
travel=bpy.data.objects.new('DD_PREVIEW_ONLY_Travel_NO_EXPORT',None);col.objects.link(travel)
travel['export']=False;travel['purpose']='Preview world translation only; gameplay Root bone remains fixed.'
rig=main_rig.copy();rig.name='DD_PREVIEW_ONLY_WalkArmature_NO_EXPORT';rig.animation_data_clear();rig.parent=travel;rig.matrix_parent_inverse=Matrix.Identity(4);col.objects.link(rig)
rig['export']=False
mesh_names=json.loads(bpy.data.texts['DD_EXPORT_MANIFEST'].as_string())['mesh_objects']
walk_meshes=[]
for name in mesh_names:
    original=bpy.data.objects[name];o=original.copy();o.name='DD_PREVIEW_ONLY_Walk_'+name;o.parent=rig;o['export']=False;col.objects.link(o)
    for m in o.modifiers:
        if m.type=='ARMATURE':m.object=rig
    walk_meshes.append(o.name)
for original in bpy.data.collections['DD_Preview_Studio'].objects:
    o=original.copy();o.name='DD_PREVIEW_ONLY_Walk_'+original.name;col.objects.link(o)
    if o.type=='CAMERA':o.data=original.data.copy();walk.camera=o
    o['export']=False
bpy.context.window.scene=walk;scene=walk
action=bpy.data.actions.new('DD_TEST_WalkInPlace_v007_NOT_GAMEPLAY');action.use_fake_user=True
rig.animation_data_create();rig.animation_data.action=action
contact=[]
for f in range(1,98):
    scene.frame_set(f)
    for p in rig.pose.bones:p.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    phase=((f-1)%32)/32
    offset=Vector((.008*math.sin(2*math.pi*phase),0,-.080+.010*math.cos(4*math.pi*phase)))
    transform('Hips',rig.data.bones['Hips'].head_local+offset,Quaternion())
    transform('Spine',rig.pose.bones['Spine'].head.copy(),Quaternion())
    for sign,side in [(1,'L'),(-1,'R')]:
        p=(phase+(0 if side=='L' else .5))%1
        if p<.5:
            y=-.15+.60*p;z=0
        else:
            u=(p-.5)*2;y=.15+.30*u-1.8*u*u+1.2*u*u*u;z=.065*math.sin(math.pi*u)**2
        foot=rig.data.bones['Foot.'+side];ankle=Vector((foot.head_local.x,y,foot.head_local.z+z))
        limb('Thigh.'+side,'Shin.'+side,'Foot.'+side,ankle,(sign*.18,-1,0),foot.tail_local-foot.head_local)
        wrist=Vector((sign*.6274,-.0473+sign*.105*math.cos(2*math.pi*phase),.7800+offset.z+.010*math.sin(2*math.pi*p)))
        limb('UpperArm.'+side,'ForeArm.'+side,'Hand.'+side,wrist,(sign*.3,-.25,-1),(0,-.025,-1))
    for pb in rig.pose.bones:
        assert max(abs(s-1) for s in pb.scale)<1e-5
        for prop in ['location','rotation_quaternion','scale']:pb.keyframe_insert(data_path=prop,frame=f,group=pb.name)
    contact.append({'frame':f,'phase':phase,'L_stance':phase<.5,'R_stance':phase>=.5})
for l in action.layers:
    for st in l.strips:
        for bag in st.channelbags:
            for fc in bag.fcurves:
                for k in fc.keyframe_points:k.interpolation=next(i.identifier for i in k.bl_rna.properties['interpolation'].enum_items if i.name=='Linear')
for f,y in [(1,.9),(97,-.9)]:
    travel.location=(0,y,0);travel.keyframe_insert(data_path='location',frame=f)
for l in travel.animation_data.action.layers:
    for st in l.strips:
        for bag in st.channelbags:
            for fc in bag.fcurves:
                for k in fc.keyframe_points:k.interpolation=next(i.identifier for i in k.bl_rna.properties['interpolation'].enum_items if i.name=='Linear')
travel.animation_data.action.name='DD_PREVIEW_ONLY_TravelAcross_1p8m_v007'
walk.frame_start=1;walk.frame_end=97;walk.render.fps=24
walk.camera.location=(-5,-3.5,2.55);walk.camera.rotation_euler=(Vector((0,0,.96))-walk.camera.location).to_track_quat('-Z','Y').to_euler();walk.camera.data.ortho_scale=4.8
walk.render.resolution_x=1280;walk.render.resolution_y=720;walk.render.resolution_percentage=100
for f in [1,9,17,25]:
    walk.frame_set(f);walk.render.filepath=str(BASE/'Previews'/f'Trial_Walk_{f:03d}.png');bpy.ops.render.render(write_still=True)
(BASE/'docs/walk_setup.json').write_text(json.dumps({'scene':walk.name,'rig':rig.name,'meshes':walk_meshes,'action':action.name,'travel':travel.name,'frames':97,'fps':24,'distance_m':1.8,'speed_m_s':.45,'stride_period_frames':32,'contacts':contact},indent=2))
bpy.context.window.scene=main_scene
print('WALK_DEMO_BUILT',walk.name,'97 frames; preview travel 1.8m')
