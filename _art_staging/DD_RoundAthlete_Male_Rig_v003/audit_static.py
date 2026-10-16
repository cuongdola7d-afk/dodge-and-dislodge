exec(compile((__import__('pathlib').Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v003')/'crouch_static.py').read_text(encoding='utf-8'),'crouch_static.py','exec'))
import hashlib, numpy as np
from mathutils.bvhtree import BVHTree
source=json.loads((BASE/'docs/source_snapshot.json').read_text(encoding='utf-8'))
main=bpy.data.actions['DD_Rig_TestPoses_v003_ONLY'];rig.animation_data.action=main
def dump(a):
    return [{'path':fc.data_path,'index':fc.array_index,'keys':[[list(k.co),k.interpolation,list(k.handle_left),list(k.handle_right)] for k in fc.keyframe_points]} for layer in a.layers for strip in layer.strips for bag in strip.channelbags for fc in bag.fcurves]
for name,original in source['actions'].items():assert dump(bpy.data.actions[name])==original,('Protected action changed',name)
new=dump(main);old=source['actions'][source['action']]
for nr,orow in zip(new,old):
    assert (nr['path'],nr['index'])==(orow['path'],orow['index'])
    assert [k[:2] for k in nr['keys'] if k[0][0]!=25]==[k[:2] for k in orow['keys'] if k[0][0]!=25],('Non-crouch key value/interpolation changed',nr['path'])
for name,digest in source['geometry'].items():
    ob=bpy.data.objects[name];h=hashlib.sha256(json.dumps({'v':[list(v.co) for v in ob.data.vertices],'f':[list(p.vertices) for p in ob.data.polygons]},sort_keys=True).encode()).hexdigest();assert h==digest
    weights={'groups':[g.name for g in ob.vertex_groups],'vertices':[[[g.group,g.weight] for g in v.groups] for v in ob.data.vertices]}
    assert weights==source['weights'][name]
for name,rows in source['rest'].items():assert max(abs(rig.data.bones[name].matrix_local[i][j]-rows[i][j]) for i in range(4) for j in range(4))<1e-7
assert hashlib.sha256(Path(source['source']).read_bytes()).hexdigest()==source['source_hash']

results={}
for label,frame in [('Neutral',1),('Crouch',25),('ThrowReady',49)]:
    scene.frame_set(frame);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get()
    pts=[];body=[];tri=0;maxinf=0;zero=0;feet={};trees={};clothpts=[]
    for name in source['mesh_objects']:
        ob=bpy.data.objects[name];e=ob.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles();ps=[e.matrix_world@v.co for v in me.vertices]
        tri+=len(me.loop_triangles);pts+=ps
        if name=='DD_Body_HeadTorso':body=ps
        if name.startswith('DD_Shorts_'):clothpts+=ps
        if name.startswith('DD_Foot_'):feet[name]={'min_z':min(p.z for p in ps),'max_z':max(p.z for p in ps)}
        for v in me.vertices:
            ws=[g.weight for g in v.groups if g.weight>1e-7];maxinf=max(maxinf,len(ws));zero+=not ws;assert abs(sum(ws)-1)<1e-6
        if name.startswith(('DD_Leg_','DD_Hand_','DD_Arm_','DD_Shorts_','DD_Body_')):
            trees[name]=BVHTree.FromPolygons(ps,[list(t.vertices) for t in me.loop_triangles],all_triangles=True)
        e.to_mesh_clear()
    assert tri==89608 and maxinf<=4 and zero==0
    preservation=0
    if label!='Crouch':
        original=np.load(str(BASE/'docs'/(label+'_evaluated_before.npy')));now=np.array([list(p) for p in pts],np.float32);preservation=float(np.max(np.linalg.norm(now-original,axis=1)));assert preservation<1e-7
        assert max(abs(p.matrix[i][j]-source['poses'][label]['bone_matrices'][p.name][i][j]) for p in rig.pose.bones for i in range(4) for j in range(4))<1e-7
    bone_length_error=max(abs((p.tail-p.head).length-p.bone.length) for p in rig.pose.bones);assert bone_length_error<1e-6
    body_ob=bpy.data.objects['DD_Body_HeadTorso'];hs=skin('Head');rigid_error=max((p-hs@v.co).length for p,v in zip(body,body_ob.data.vertices));assert rigid_error<1e-6
    pairs=[]
    for side in ['L','R']:
        for piece in ['DD_Leg_'+side,'DD_Hand_'+side,'DD_Hand_Thumb_'+side]:
            for obstacle in ['DD_Shorts_Shell','DD_Body_HeadTorso']:pairs.append((piece,obstacle))
        pairs.append(('DD_Leg_'+side,'DD_Shorts_Hem_'+side))
    intersections=[{'a':a,'b':b,'triangle_pairs':len(trees[a].overlap(trees[b]))} for a,b in pairs];intersections=[r for r in intersections if r['triangle_pairs']]
    knee_flex={};wrist_bend={}
    for side in ['L','R']:
        a=rig.pose.bones['Thigh.'+side];b=rig.pose.bones['Shin.'+side];knee_flex[side]=math.degrees((a.tail-a.head).angle(b.tail-b.head))
        a=rig.pose.bones['ForeArm.'+side];b=rig.pose.bones['Hand.'+side];wrist_bend[side]=math.degrees((a.tail-a.head).angle(b.tail-b.head))
    results[label]={'frame':frame,'hips_control_z':rig.pose.bones['Hips'].head.z,'hip_socket_z':{s:rig.pose.bones['Thigh.'+s].head.z for s in ['L','R']},'body_head_top':max(p.z for p in body),'body_head_extent':max(p.z for p in body)-min(p.z for p in body),'full_height':max(p.z for p in pts)-min(p.z for p in pts),'feet':feet,'joints':{s:{'hip':list(rig.pose.bones['Thigh.'+s].head),'knee':list(rig.pose.bones['Shin.'+s].head),'ankle':list(rig.pose.bones['Foot.'+s].head)} for s in ['L','R']},'knee_flex_degrees':knee_flex,'wrist_bend_degrees':wrist_bend,'intersections':intersections,'export_triangles':tri,'max_influences':maxinf,'unassigned':zero,'rigid_body_error_m':rigid_error,'bone_length_error_m':bone_length_error,'protected_mesh_position_error_m':preservation}
    print('STATIC_AUDIT',label,json.dumps(results[label]),flush=True)
for f in range(1,98):
    scene.frame_set(f);p=rig.pose.bones['Root'];assert p.location.length<1e-7 and abs(p.rotation_quaternion.w-1)<1e-7 and sum(x*x for x in list(p.rotation_quaternion)[1:])<1e-14
    assert max(abs(x-1) for p in rig.pose.bones for x in p.scale)<1e-5
scene.frame_set(25)
report={'source':source['source'],'source_hash':source['source_hash'],'action':main.name,'crouch_frame':25,'protected_actions':list(source['actions']),'protected_actions_unchanged':True,'rest_pose_unchanged':True,'weights_unchanged':True,'geometry_unchanged':True,'export_bones':len(rig.data.bones),'export_triangles':89608,'before':{k:{n:v for n,v in p.items() if n!='bone_matrices'} for k,p in source['poses'].items()},'after':results,'root_frames_checked':97,'video_regenerated':False,'pose_parameters':{'hips_drop_from_rest_m':.32,'body_lean_degrees':10,'Hip_LR_tuck_rotation_degrees':10,'feet_centers_distance_m':.70,'feet_outward_yaw_degrees':16}}
(BASE/'docs/Male_Rig_v003_metrics.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('STATIC_AUDIT_COMPLETE')
