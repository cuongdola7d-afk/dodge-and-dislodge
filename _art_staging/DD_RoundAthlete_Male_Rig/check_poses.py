import bpy,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig')
target=json.loads((BASE/'docs/target.json').read_text());PREFIX=target['prefix']
path=BASE/'docs'/f'{PREFIX}_metrics.json';report=json.loads(path.read_text(encoding='utf-8'))
scene=bpy.context.scene;rig=bpy.data.objects['DD_Armature']
meshes=[bpy.data.objects[r['object']] for r in report['weight_audit']]
pairs=[('DD_Arm_L','DD_Body_HeadTorso'),('DD_Arm_R','DD_Body_HeadTorso'),('DD_Hand_L','DD_Body_HeadTorso'),('DD_Hand_R','DD_Body_HeadTorso'),('DD_Hand_Thumb_L','DD_Body_HeadTorso'),('DD_Hand_Thumb_R','DD_Body_HeadTorso'),('DD_Hand_L','DD_Shorts_Shell'),('DD_Hand_R','DD_Shorts_Shell'),('DD_Leg_L','DD_Shorts_Shell'),('DD_Leg_R','DD_Shorts_Shell'),('DD_Leg_L','DD_Body_HeadTorso'),('DD_Leg_R','DD_Body_HeadTorso')]
pose_metrics={}
for label,frame in [('Neutral',1),('Crouch',25),('ThrowReady',49),('Step',73)]:
    scene.frame_set(frame);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get()
    points=[];trees={};triangles=0;foot_bounds={};mesh_positions={}
    for ob in meshes:
        e=ob.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles();pts=[e.matrix_world@v.co for v in me.vertices]
        triangles+=len(me.loop_triangles);points.extend(pts);mesh_positions[ob.name]=pts
        if ob.name in {n for pair in pairs for n in pair}:trees[ob.name]=BVHTree.FromPolygons(pts,[list(p.vertices) for p in me.polygons])
        if ob.name.startswith('DD_Foot_'):foot_bounds[ob.name]={'min_z':min(p.z for p in pts),'max_z':max(p.z for p in pts)}
        e.to_mesh_clear()
    lo=[min(p[i] for p in points) for i in range(3)];hi=[max(p[i] for p in points) for i in range(3)]
    intersections=[{'a':a,'b':b,'intersecting_triangle_pairs':len(trees[a].overlap(trees[b]))} for a,b in pairs]
    # When Head has no relative motion, every egg-body vertex must undergo one rigid transform.
    body=bpy.data.objects['DD_Body_HeadTorso'];pb=rig.pose.bones['Spine'];skin=rig.matrix_world@pb.matrix@pb.bone.matrix_local.inverted()@rig.matrix_world.inverted()
    original=[body.matrix_world@v.co for v in body.data.vertices]
    actual=mesh_positions[body.name]
    rigid_error=max((actual[i]-skin@p).length for i,p in enumerate(original))
    assert rigid_error<1e-5,(label,'Egg shape changed',rigid_error)
    assert triangles==report['export_triangles']
    pose_metrics[label]={'frame':frame,'bounds_min_m':lo,'bounds_max_m':hi,'actual_height_m':hi[2]-lo[2],'top_from_ground_m':hi[2],'foot_bounds':foot_bounds,'triangles_after_modifiers':triangles,'egg_rigid_transform_max_error_m':rigid_error,'intersections':intersections,'root_location':list(rig.pose.bones['Root'].location),'root_rotation_quaternion':list(rig.pose.bones['Root'].rotation_quaternion)}
    scene.camera.location=(3.8,-6,2.6);scene.camera.rotation_euler=(Vector((0,0,1))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(BASE/'Previews'/f'{PREFIX}_{label}.png');bpy.ops.render.render(write_still=True)
    print('POSE',label,'height',hi[2]-lo[2],'foot min',min(v['min_z'] for v in foot_bounds.values()),'rigid egg error',rigid_error,flush=True)
    print('COLLISIONS',label,[(i['a'],i['b'],i['intersecting_triangle_pairs']) for i in intersections if i['intersecting_triangle_pairs']],flush=True)
    if label=='Crouch':
        for view,loc in [('Front',(0,-6,1)),('Side',(6,0,1))]:
            scene.camera.location=loc;scene.camera.rotation_euler=(Vector((0,0,1))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
            scene.render.filepath=str(BASE/'Previews'/f'{PREFIX}_Crouch_{view}.png');bpy.ops.render.render(write_still=True)
report['poses']=pose_metrics;path.write_text(json.dumps(report,indent=2),encoding='utf-8')
scene.frame_set(1)
scene.camera.location=(3.8,-6,2.6);scene.camera.rotation_euler=(Vector((0,0,1))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath='//../Previews/'+PREFIX+'_Neutral.png'
print('Pose audit and previews complete')
