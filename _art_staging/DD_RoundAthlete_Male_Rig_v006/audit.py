from pathlib import Path
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v006')
exec(compile((BASE/'measure.py').read_text(),'measure.py','exec'))
import hashlib,numpy as np
chosen=json.loads((BASE/'docs/chosen.json').read_text())
pose(**chosen['params'],log=False)
main=rig.animation_data.action
assert main.name=='DD_Rig_TestPoses_v006_ONLY'

def actiondump(a):
    return [{'path':fc.data_path,'index':fc.array_index,'keys':[[list(k.co),k.interpolation,list(k.handle_left),list(k.handle_right)] for k in fc.keyframe_points]} for l in a.layers for st in l.strips for bag in st.channelbags for fc in bag.fcurves]

for name,rows in source['actions'].items():
    assert actiondump(bpy.data.actions[name])==rows,('Protected action changed',name)
newrows=actiondump(main);oldrows=source['actions'][source['source_action']]
assert len(newrows)==len(oldrows)
for new,old in zip(newrows,oldrows):
    assert (new['path'],new['index'])==(old['path'],old['index'])
    assert [k[:2] for k in new['keys'] if k[0][0]!=25]==[k[:2] for k in old['keys'] if k[0][0]!=25]
for name,digest in source['geometry'].items():
    o=bpy.data.objects[name]
    actual=hashlib.sha256(json.dumps({'v':[list(v.co) for v in o.data.vertices],'f':[list(p.vertices) for p in o.data.polygons]},sort_keys=True).encode()).hexdigest()
    assert actual==digest
    assert {'groups':[g.name for g in o.vertex_groups],'v':[[[g.group,g.weight] for g in v.groups] for v in o.data.vertices]}==source['weights'][name]
for name,rows in source['rest'].items():
    assert max(abs(rig.data.bones[name].matrix_local[i][j]-rows[i][j]) for i in range(4) for j in range(4))<1e-7
assert hashlib.sha256(Path(source['source']).read_bytes()).hexdigest()==source['source_hash']

results={}
for label,f in [('Neutral',1),('Crouch',25),('ThrowReady',49)]:
    scene.frame_set(f);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get()
    points=[];tri=0;maxinf=0;zero=0;bodyerror=0
    for name in source['mesh_objects']:
        o=bpy.data.objects[name];e=o.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles()
        ps=[e.matrix_world@v.co for v in me.vertices];points+=ps;tri+=len(me.loop_triangles)
        for v in me.vertices:
            ws=[g.weight for g in v.groups if g.weight>1e-7]
            maxinf=max(maxinf,len(ws));zero+=not ws;assert abs(sum(ws)-1)<1e-6
        if name=='DD_Body_HeadTorso':bodyerror=max((p-skin('Head')@v.co).length for p,v in zip(ps,o.data.vertices))
        e.to_mesh_clear()
    assert tri==89608 and len(rig.data.bones)==20 and zero==0 and maxinf<=4 and bodyerror<1e-6
    m=measure(True)
    m.update({'frame':f,'export_triangles':tri,'max_influences':maxinf,'unassigned':zero,'rigid_egg_error_m':bodyerror,'body_head_extent':m['body_top']-m['body_bottom']})
    m['joints']={s:{'hip':list(rig.pose.bones['Thigh.'+s].head),'knee':list(rig.pose.bones['Shin.'+s].head),'ankle':list(rig.pose.bones['Foot.'+s].head)} for s in ['L','R']}
    m['wrist_bend_degrees']={s:math.degrees((rig.pose.bones['ForeArm.'+s].tail-rig.pose.bones['ForeArm.'+s].head).angle(rig.pose.bones['Hand.'+s].tail-rig.pose.bones['Hand.'+s].head)) for s in ['L','R']}
    if label!='Crouch':
        original=np.load(str(BASE/'docs'/(label+'_before.npy')))
        error=float(np.max(np.linalg.norm(np.array([list(p) for p in points],np.float32)-original,axis=1)))
        assert error==0;m['protected_mesh_position_error_m']=error
        assert max(abs(p.matrix[i][j]-source['poses'][label]['bones'][p.name][i][j]) for p in rig.pose.bones for i in range(4) for j in range(4))<1e-7
    else:
        assert not m['collisions'] and m['cloth_bottom']>=.04 and abs(m['feet_min'])<1e-5
        assert 1.54<m['height']<1.56
    m['bone_length_error_m']=max(abs((p.tail-p.head).length-p.bone.length) for p in rig.pose.bones)
    assert m['bone_length_error_m']<1e-6
    results[label]=m
for frame in range(1,98):
    scene.frame_set(frame);p=rig.pose.bones['Root']
    assert p.location.length<1e-7 and abs(p.rotation_quaternion.w-1)<1e-7 and sum(x*x for x in list(p.rotation_quaternion)[1:])<1e-14
    assert max(abs(x-1) for p in rig.pose.bones for x in p.scale)<1e-5

