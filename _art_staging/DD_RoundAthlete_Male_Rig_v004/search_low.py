exec(compile((__import__('pathlib').Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v004')/'low_crouch.py').read_text(encoding='utf-8'),'low_crouch.py','exec'))
from mathutils.bvhtree import BVHTree
source=json.loads((BASE/'docs/source_snapshot.json').read_text())

def measure(check_collision=False):
    bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get();points=[];body=[];cloth=[];foot=[];hands=[];trees={}
    for name in source['mesh_objects']:
        o=bpy.data.objects[name];e=o.evaluated_get(dep);me=e.to_mesh();ps=[e.matrix_world@v.co for v in me.vertices];points+=ps
        if name=='DD_Body_HeadTorso':body=ps
        if name.startswith('DD_Shorts_'):cloth+=ps
        if name.startswith('DD_Foot_'):foot+=ps
        if name.startswith('DD_Hand_'):hands+=ps
        if check_collision and name.startswith(('DD_Leg_','DD_Foot_','DD_Hand_','DD_Shorts_','DD_Body_')):
            me.calc_loop_triangles();trees[name]=BVHTree.FromPolygons(ps,[list(t.vertices) for t in me.loop_triangles],all_triangles=True)
        e.to_mesh_clear()
    collision=[]
    if check_collision:
        pairs=[]
        for side in ['L','R']:
            for part in ['DD_Leg_'+side,'DD_Hand_'+side,'DD_Hand_Thumb_'+side]:
                for obstacle in ['DD_Body_HeadTorso','DD_Shorts_Shell']:pairs.append((part,obstacle))
            pairs += [('DD_Leg_'+side,'DD_Shorts_Hem_'+side),('DD_Foot_'+side,'DD_Shorts_Shell')]
        pairs.append(('DD_Leg_L','DD_Leg_R'))
        collision=[{'a':a,'b':b,'count':len(trees[a].overlap(trees[b]))} for a,b in pairs]
        collision=[p for p in collision if p['count']]
    flex={s:math.degrees((rig.pose.bones['Thigh.'+s].tail-rig.pose.bones['Thigh.'+s].head).angle(rig.pose.bones['Shin.'+s].tail-rig.pose.bones['Shin.'+s].head)) for s in ['L','R']}
    return {'height':max(p.z for p in points)-min(p.z for p in points),'body_top':max(p.z for p in body),'body_bottom':min(p.z for p in body),'cloth_bottom':min(p.z for p in cloth),'feet_min':min(p.z for p in foot),'hands_min':min(p.z for p in hands),'hip_socket_z':rig.pose.bones['Thigh.L'].head.z,'hips_z':rig.pose.bones['Hips'].head.z,'knee_flex':flex,'collisions':collision}

def coarse():
    rows=[]
    for lean in [10,15,20,25,30]:
        for drop in [.36,.38,.40,.42,.44,.46,.48,.50]:
            try:
                pose(drop=drop,lean=lean,log=False);m=measure()
                m['params']={'drop':drop,'lean':lean,'hip_tuck':10,'foot_x':.40,'foot_y':-.02,'pole_x':1.25,'pole_y':-1.0}
                m['valid_floor']=m['cloth_bottom']>=.005 and m['body_bottom']>.025 and m['hands_min']>.02 and abs(m['feet_min'])<1e-5 and m['hip_socket_z']>.06 and max(m['knee_flex'].values())<=155
                rows.append(m)
            except AssertionError:pass
    (BASE/'docs/coarse_search.json').write_text(json.dumps(rows,indent=2))
    good=sorted([r for r in rows if r['valid_floor']],key=lambda r:r['height'])
    print('COARSE_LOWEST',json.dumps(good[:8]));return good
