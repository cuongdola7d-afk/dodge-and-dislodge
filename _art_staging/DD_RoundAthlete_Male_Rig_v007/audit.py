import bpy,json,hashlib,math,numpy as np
from pathlib import Path
from mathutils import Matrix,Vector
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v007')
source=json.loads((BASE/'docs/source_snapshot.json').read_text())
def actiondump(a):
    return [{'path':fc.data_path,'index':fc.array_index,'keys':[[list(k.co),k.interpolation,list(k.handle_left),list(k.handle_right)] for k in fc.keyframe_points]} for l in a.layers for st in l.strips for bag in st.channelbags for fc in bag.fcurves]
for name,rows in source['actions'].items():assert actiondump(bpy.data.actions[name])==rows,('Protected action changed',name)
assert hashlib.sha256(Path(source['source']).read_bytes()).hexdigest()==source['source_hash']
main=bpy.data.actions['DD_Rig_TestPoses_v007_ONLY'];rig=bpy.data.objects['DD_Armature'];scene=bpy.data.scenes.get('DD_RoundAthlete_Male_Rig_v007') or bpy.data.scenes['DD_RoundAthlete_Male_Rig_v006']
bpy.context.window.scene=scene;rig.animation_data.action=main
oldrows=source['actions'][source['source_action']];newrows=actiondump(main)
for nr,old in zip(newrows,oldrows):
    assert (nr['path'],nr['index'])==(old['path'],old['index'])
    changed=nr['path'] in ['pose.bones["Hand.R"].rotation_quaternion','pose.bones["ForeArm.R"].rotation_quaternion']
    assert [k[:2] for k in nr['keys'] if not(changed and k[0][0]==49)]==[k[:2] for k in old['keys'] if not(changed and k[0][0]==49)]
for name,digest in source['geometry'].items():
    o=bpy.data.objects[name]
    assert hashlib.sha256(json.dumps({'v':[list(v.co) for v in o.data.vertices],'f':[list(p.vertices) for p in o.data.polygons]},sort_keys=True).encode()).hexdigest()==digest
    assert {'groups':[g.name for g in o.vertex_groups],'v':[[[g.group,g.weight] for g in v.groups] for v in o.data.vertices]}==source['weights'][name]
for name,rows in source['rest'].items():assert max(abs(rig.data.bones[name].matrix_local[i][j]-rows[i][j]) for i in range(4) for j in range(4))<1e-7
exec(compile((BASE/'measure.py').read_text(),'measure.py','exec'))
checks={}
for label,frame in [('Neutral',1),('Crouch',25),('ThrowReady',49),('Step',73)]:
    scene.frame_set(frame);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get();points=[];tri=0;maxinf=0;unassigned=0
    for name in source['mesh_objects']:
        o=bpy.data.objects[name];e=o.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles();tri+=len(me.loop_triangles);points += [list(e.matrix_world@v.co) for v in me.vertices]
        for v in me.vertices:
            ws=[g.weight for g in v.groups if g.weight>1e-7];maxinf=max(maxinf,len(ws));unassigned+=not ws;assert abs(sum(ws)-1)<1e-6
        e.to_mesh_clear()
    m=measure(True);m.update({'frame':frame,'export_triangles':tri,'max_influences':maxinf,'unassigned':unassigned})
    assert tri==89608 and maxinf<=4 and unassigned==0
    if label!='ThrowReady':
        before=np.load(str(BASE/'docs'/(label+'_before.npy')));now=np.array(points,np.float32)
        error=float(np.max(np.linalg.norm(now-before,axis=1)));assert error==0;m['protected_mesh_error_m']=error
    else:
        assert not m['collisions']
        # The elbow/wrist positions and entire pose outside two axial bone rotations are unchanged.
        for p in rig.pose.bones:
            before=Matrix(source['poses'][label]['bones'][p.name])
            assert (p.head-before.translation).length<1e-6
            if p.name not in ['ForeArm.R','Hand.R']:assert max(abs(p.matrix[i][j]-before[i][j]) for i in range(4) for j in range(4))<1e-6
    checks[label]=m
for f in range(1,98):
    scene.frame_set(f);p=rig.pose.bones['Root'];assert max(abs(p.matrix_basis[i][j]-Matrix.Identity(4)[i][j]) for i in range(4) for j in range(4))<1e-7
    assert max(abs(s-1) for p in rig.pose.bones for s in p.scale)<1e-5

walkinfo=json.loads((BASE/'docs/walk_setup.json').read_text());walk=bpy.data.scenes[walkinfo['scene']]
bpy.context.window.scene=walk;rig=bpy.data.objects[walkinfo['rig']]
walkmap={name:'DD_PREVIEW_ONLY_Walk_'+name for name in source['mesh_objects']}
measure_code=(BASE/'measure.py').read_text().split('def measure(')[1]
exec('def measure('+measure_code.replace('o=bpy.data.objects[name]','o=bpy.data.objects[walkmap[name]]'))
walk_checks=[];planted_last={};maxslide=0;maxstancez=0;minfoot=1;maximum_swing=0
for f in range(1,98):
    walk.frame_set(f);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get()
    m=measure(True)
    # Pose bone Root remains local identity; the separate preview travel object moves the character.
    assert max(abs(rig.pose.bones['Root'].matrix_basis[i][j]-Matrix.Identity(4)[i][j]) for i in range(4) for j in range(4))<1e-7
    assert max(abs(s-1) for p in rig.pose.bones for s in p.scale)<1e-5
    for side in ['L','R']:
        e=bpy.data.objects[walkmap['DD_Foot_'+side]].evaluated_get(dep);me=e.to_mesh();ps=np.array([list(e.matrix_world@v.co) for v in me.vertices]);e.to_mesh_clear()
        z=float(ps[:,2].min());minfoot=min(minfoot,z);maximum_swing=max(maximum_swing,z)
        p=(((f-1)/32)+(0 if side=='L' else .5))%1;stance=p<.5
        if stance:
            maxstancez=max(maxstancez,abs(z))
            if side in planted_last and planted_last[side][0]==f-1:maxslide=max(maxslide,float(np.max(np.linalg.norm(ps-planted_last[side][1],axis=1))))
            planted_last[side]=(f,ps)
        else:planted_last.pop(side,None)
    walk_checks.append({'frame':f,'collisions':m['collisions']})
assert maxstancez<1e-5 and maxslide<1e-5 and minfoot>-1e-5
collisions=[r for r in walk_checks if r['collisions']]
report={'source':source['source'],'source_hash':source['source_hash'],'protected_actions_unchanged':True,'geometry_weights_rest_unchanged':True,'static_action':main.name,'throw_action':'DD_Test_NeutralToThrowReady_v007','throw_fix':{'bones':['ForeArm.R','Hand.R'],'axial_roll_degrees':{'ForeArm.R':100,'Hand.R':135},'note':'Only forearm/hand axial pose rotations; elbow and wrist joint positions unchanged; glove thumb geometry unchanged.'},'poses':checks,'export_bones':20,'export_triangles':89608,'export_meshes':27,'walk':{'scene':walk.name,'action':walkinfo['action'],'frames':97,'fps':24,'duration_s':97/24,'distance_m':1.8,'max_plant_frame_drift_m':maxslide,'max_stance_sole_z_error_m':maxstancez,'minimum_sole_z_m':minfoot,'max_swing_sole_height_m':maximum_swing,'collision_frames':collisions,'note':'Blender review demo, not validated gameplay locomotion. World travel is on excluded preview object, Root bone has no motion.'},'unity_modified':False,'unity_tested':False}
(BASE/'docs/Male_Rig_v007_metrics.json').write_text(json.dumps(report,indent=2))
bpy.context.window.scene=scene;scene.frame_set(49)
print('AUDIT',json.dumps({'protected_pose_errors':{k:v.get('protected_mesh_error_m') for k,v in checks.items()},'walk_max_plant_drift_m':maxslide,'walk_collision_frames':collisions}))
