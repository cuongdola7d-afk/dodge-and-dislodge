exec(compile((__import__('pathlib').Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v002')/'pose_tools.py').read_text(encoding='utf-8'),'pose_tools.py','exec'))
from mathutils.bvhtree import BVHTree

main=rig.animation_data.action
assert main.name=='DD_Rig_TestPoses_v002_ONLY'
ball=bpy.data.objects['DD_PREVIEW_ONLY_Ball_NO_EXPORT']
clips=[]
for name,fn in [('DD_Test_NeutralToCrouch_v002',crouch),('DD_Test_NeutralToThrowReady_v002',throw_ready)]:
    old=bpy.data.actions.get(name)
    if old is not None:
        if old==rig.animation_data.action:rig.animation_data.action=main
        bpy.data.actions.remove(old)
    action=bpy.data.actions.new(name);action.use_fake_user=True;rig.animation_data.action=action
    previous={}
    for frame in range(1,50):
        scene.frame_set(frame);fn(min(1,(frame-1)/36))
        for pb in rig.pose.bones:
            q=pb.rotation_quaternion
            if pb.name in previous and q.dot(previous[pb.name])<0:q.negate()
            previous[pb.name]=q.copy()
        key_pose(frame)
    for fc in action_curves(action):
        for kp in fc.keyframe_points:kp.interpolation=next(i.identifier for i in kp.bl_rna.properties['interpolation'].enum_items if i.name=='Linear')
    clips.append(action)
    print('BAKED',name,'49 frames',flush=True)
rig.animation_data.action=main

def measure(label,frame,collision=True):
    scene.frame_set(frame);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get()
    pts=[];bodypts=[];feet={};trees={};count=0;egg_error=0;detail_error=0;maxinf=0;zero=0;maxsum=0
    headskin=skin_matrix('Head')
    pairs=[]
    for side in ['L','R']:
        for part in ['DD_Hand_','DD_Hand_Thumb_','DD_Leg_']:
            for obstacle in ['DD_Body_HeadTorso','DD_Shorts_Shell']:
                pairs.append((part+side,obstacle))
        pairs.append(('DD_Leg_'+side,'DD_Shorts_Hem_'+side))
        pairs.append(('DD_Arm_'+side,'DD_Body_HeadTorso'))
    needed={n for pair in pairs for n in pair}
    for name in mesh_names:
        ob=bpy.data.objects[name];e=ob.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles()
        positions=[e.matrix_world@v.co for v in me.vertices];pts.extend(positions);count+=len(me.loop_triangles)
        for v in me.vertices:
            ws=[g.weight for g in v.groups if g.weight>1e-7];maxinf=max(maxinf,len(ws));zero+=not ws;maxsum=max(maxsum,abs(sum(ws)-1))
        if name=='DD_Body_HeadTorso':
            bodypts=positions
            egg_error=max((p-headskin@(ob.matrix_world@v.co)).length for p,v in zip(positions,ob.data.vertices))
        if name.startswith('DD_Foot_'):feet[name]={'min_z':min(p.z for p in positions),'max_z':max(p.z for p in positions)}
        if collision and name in needed:trees[name]=BVHTree.FromPolygons(positions,[list(t.vertices) for t in me.loop_triangles],all_triangles=True)
        e.to_mesh_clear()
    overlaps=[]
    if collision:
        overlaps=[{'a':a,'b':b,'triangle_pairs':len(trees[a].overlap(trees[b]))} for a,b in pairs]
    bone_scale_error=max(abs(v-1) for pb in rig.pose.bones for v in pb.scale)
    length_error=max(abs((pb.tail-pb.head).length-pb.bone.length) for pb in rig.pose.bones)
    root=rig.pose.bones['Root']
    assert root.location.length<1e-6 and abs(root.rotation_quaternion.w-1)<1e-6 and max(abs(v-1) for v in root.scale)<1e-6
    assert bone_scale_error<1e-5 and length_error<1e-5 and count==89608 and zero==0 and maxinf<=4 and maxsum<1e-6 and egg_error<1e-5
    return {'label':label,'frame':frame,'height_with_accessories_m':max(p.z for p in pts)-min(p.z for p in pts),'top_with_accessories_from_ground_m':max(p.z for p in pts),'body_head_extent_m':max(p.z for p in bodypts)-min(p.z for p in bodypts),'body_head_top_from_ground_m':max(p.z for p in bodypts),'feet':feet,'export_triangles':count,'max_influences':maxinf,'unassigned':zero,'weight_sum_error':maxsum,'egg_rigid_error_m':egg_error,'bone_length_error_m':length_error,'bone_scale_error':bone_scale_error,'root_fixed':True,'knees':{s:list(rig.pose.bones['Shin.'+s].head) for s in ['L','R']},'ankles':{s:list(rig.pose.bones['Foot.'+s].head) for s in ['L','R']},'intersections':[o for o in overlaps if o['triangle_pairs']]}

poses={}
rig.animation_data.action=main
for label,frame in [('Neutral',1),('Crouch',25),('ThrowReady',49),('Step',73)]:
    poses[label]=measure(label,frame)
    print('POSE_AUDIT',label,json.dumps(poses[label]),flush=True)
transitions={}
for action in clips:
    rig.animation_data.action=action;rows=[]
    for frame in range(1,50):
        row=measure(action.name,frame,collision=True);rows.append(row)
    transitions[action.name]=rows
    collisions=[{'frame':r['frame'],'intersections':[o for o in r['intersections'] if not o['a'].startswith('DD_Arm_')]} for r in rows]
    print('TRANSITION_AUDIT',action.name,'non_shoulder_collisions',[r for r in collisions if r['intersections']],flush=True)
rig.animation_data.action=main;scene.frame_set(1)
report={'version':2,'source':snapshot['source'],'source_hash':snapshot['source_hash'],'main_action':main.name,'main_frames':{'Neutral':1,'Crouch':25,'ThrowReady':49,'Step':73,'NeutralEnd':97},'transition_actions':[a.name for a in clips],'export_bones':len(rig.data.bones),'export_triangles':89608,'poses':poses,'transition_frames':transitions,'right_hand_throw':True,'ball_excluded_from_character_export':True}
(BASE/'docs/Male_Rig_v002_metrics.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_Rig_v002.blend'))
print('BAKE_AND_AUDIT_COMPLETE')
