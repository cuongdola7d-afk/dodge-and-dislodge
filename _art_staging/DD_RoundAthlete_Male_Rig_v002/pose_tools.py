import bpy, math, json, hashlib
from pathlib import Path
from mathutils import Vector, Matrix, Quaternion

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v002')
scene=bpy.context.scene
rig=bpy.data.objects['DD_Armature']
snapshot=json.loads((BASE/'docs/source_snapshot.json').read_text(encoding='utf-8'))
mesh_names=list(snapshot['meshes'])

def smooth(t):
    t=max(0,min(1,t));return t*t*(3-2*t)

def reset():
    for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()

def segment(name,head,tail):
    pb=rig.pose.bones[name]; b=pb.bone
    head=Vector(head); delta=(b.tail_local-b.head_local).rotation_difference(Vector(tail)-head)
    q=delta@b.matrix_local.to_quaternion()
    pb.matrix=Matrix.Translation(head)@q.to_matrix().to_4x4()
    bpy.context.view_layer.update()

def bone_transform(name,head,world_rotation):
    b=rig.data.bones[name]
    rig.pose.bones[name].matrix=Matrix.Translation(Vector(head))@world_rotation.to_matrix().to_4x4()@b.matrix_local.to_quaternion().to_matrix().to_4x4()
    bpy.context.view_layer.update()

def skin_matrix(name):
    p=rig.pose.bones[name];return p.matrix@p.bone.matrix_local.inverted()

def solve_two(a,target,l1,l2,pole):
    a=Vector(a);target=Vector(target);d=target-a;dist=d.length
    assert abs(l1-l2)+1e-7<dist<l1+l2+1e-6,('Target unreachable',list(a),list(target),dist,l1+l2)
    direction=d/dist;p=Vector(pole);p=p-direction*p.dot(direction)
    assert p.length>1e-6
    p.normalize();along=(l1*l1-l2*l2+dist*dist)/(2*dist)
    return a+direction*along+p*math.sqrt(max(0,l1*l1-along*along))

def rest_pole(upper,lower):
    a=upper.head_local;k=lower.head_local;b=lower.tail_local;d=(b-a).normalized()
    return (k-a-d*(k-a).dot(d)).normalized()

def leg(side,ankle,yaw,pole):
    a=rig.pose.bones['Thigh.'+side].head.copy()
    up=rig.data.bones['Thigh.'+side];lo=rig.data.bones['Shin.'+side]
    k=solve_two(a,ankle,up.length,lo.length,pole)
    segment(up.name,a,k);segment(lo.name,k,ankle)
    foot=rig.data.bones['Foot.'+side]
    q=Quaternion((0,0,1),math.radians(yaw))
    segment(foot.name,ankle,Vector(ankle)+q@(foot.tail_local-foot.head_local))

def arm(side,wrist,pole,hand_direction):
    a=rig.pose.bones['UpperArm.'+side].head.copy()
    up=rig.data.bones['UpperArm.'+side];lo=rig.data.bones['ForeArm.'+side]
    k=solve_two(a,wrist,up.length,lo.length,pole)
    segment(up.name,a,k);segment(lo.name,k,wrist)
    segment('Hand.'+side,wrist,Vector(wrist)+Vector(hand_direction).normalized()*rig.data.bones['Hand.'+side].length)

def prepare():
    if not rig.get('pose_revision_v002_initialized'):
        a=rig.animation_data.action.copy();a.name='DD_Rig_TestPoses_v002_ONLY';a.use_fake_user=True
        rig.animation_data.action=a;rig['pose_revision_v002_initialized']=True
        (BASE/'docs/working_action.txt').write_text(a.name)
    # Keep the whole egg rigid: Head counter-rotation must not twist a single combined head/torso mesh.
    # Rigid shorts follow the egg and keep their approved hem shape instead of partial thigh rotation.
    replace=next(i.identifier for i in bpy.types.VertexGroup.bl_rna.functions['add'].parameters['type'].enum_items if i.name=='Replace')
    changed=['DD_Body_HeadTorso','DD_Shorts_Shell','DD_Shorts_Waistband','DD_Shorts_Hem_L','DD_Shorts_Hem_R']
    for name in changed:
        ob=bpy.data.objects[name]
        for vg in list(ob.vertex_groups):ob.vertex_groups.remove(vg)
        vg=ob.vertex_groups.new(name='Head');vg.add(list(range(len(ob.data.vertices))),1.0,replace)
    (BASE/'docs/weight_changes.json').write_text(json.dumps({'objects':changed,'change':'Rigid Head weight 1.0. Preserve egg under counter-turn and preserve shorts hem shape; no rest pose or geometry edits.'},indent=2))

def set_body(offset,hip_yaw,spine_yaw,lean,head_yaw):
    offset=Vector(offset)
    hip=rig.data.bones['Hips'];bone_transform('Hips',hip.head_local+offset,Quaternion((0,0,1),math.radians(hip_yaw)))
    sphead=rig.pose.bones['Spine'].head.copy()
    leanq=Quaternion((1,0,0),math.radians(lean))
    bone_transform('Spine',sphead,Quaternion((0,0,1),math.radians(spine_yaw))@leanq)
    head=rig.pose.bones['Head'].head.copy()
    bone_transform('Head',head,Quaternion((0,0,1),math.radians(head_yaw))@leanq)

def refine_shorts_weights(amount=.20):
    replace=next(i.identifier for i in bpy.types.VertexGroup.bl_rna.functions['add'].parameters['type'].enum_items if i.name=='Replace')
    for name in ['DD_Shorts_Shell','DD_Shorts_Hem_L','DD_Shorts_Hem_R']:
        ob=bpy.data.objects[name]
        for vg in list(ob.vertex_groups):ob.vertex_groups.remove(vg)
        groups={n:ob.vertex_groups.new(name=n) for n in ['Head','Thigh.L','Thigh.R']}
        for v in ob.data.vertices:
            co=ob.matrix_world@v.co;side='L' if co.x>0 else 'R'
            # Each separate hem uses the same weights at every vertex: no differential flare.
            w=amount if 'Hem_' in name else amount*(1-smooth((co.z-.625)/.175))
            if name.endswith('_L'):side='L'
            if name.endswith('_R'):side='R'
            groups['Head'].add([v.index],1-w,replace)
            if w>1e-7:groups['Thigh.'+side].add([v.index],w,replace)

def shoulders(yaw,droop):
    # Move the shoulder girdle around the egg without rotating the face away from aim.
    skin=skin_matrix('Head');center=Vector((0,.0104,1.231));q=Quaternion((0,0,1),math.radians(yaw))
    for side in ['L','R']:
        b=rig.data.bones['Clavicle.'+side]
        h=skin@(center+q@(b.head_local-center))
        direction=q@(b.tail_local-b.head_local);direction.z-=droop
        direction.normalize();segment(b.name,h,h+skin.to_3x3()@direction*b.length)

def crouch(t=1):
    phase=smooth(min(1,t/.18))
    t=smooth(max(0,(t-.18)/.82));reset()
    set_body((0,.025*t,-.220*t),0,0,12*t,0)
    shoulders(0,.020*t)
    for sign,side in [(1,'L'),(-1,'R')]:
        f=rig.data.bones['Foot.'+side];ankle=f.head_local.lerp(Vector((sign*.36,.04,f.head_local.z)),t)
        up=rig.data.bones['Thigh.'+side];lo=rig.data.bones['Shin.'+side]
        initial=rest_pole(up,lo)
        angle0=math.atan2(initial.y,initial.x)
        angle1=2*math.pi if side=='L' else -math.pi
        angle=angle0+(angle1-angle0)*phase
        # Sweep forward into the outward knee plane early; avoid interpolating opposite poles through zero.
        pole=Vector((math.cos(angle),math.sin(angle),initial.z*(1-phase))).normalized()
        leg(side,ankle,sign*18*t,pole)
        rest_w=rig.data.bones['Hand.'+side].head_local
        goal=Vector((.60,-.38,.665)) if side=='L' else Vector((-.49,-.43,.695))
        au=rig.data.bones['UpperArm.'+side];al=rig.data.bones['ForeArm.'+side]
        ap=rest_pole(au,al).lerp(Vector((sign*.4,-.4,-1)).normalized(),t)
        hd=rig.data.bones['Hand.'+side].tail_local-rest_w
        final_hd=Vector((.02,-.08,-.15)) if side=='L' else Vector((-.02,-.12,-.12))
        arm(side,rest_w.lerp(goal,t),ap,hd.lerp(final_hd,t))

def throw_ready(t=1):
    t=smooth(t);reset()
    set_body((0,0,-.040*t),-20*t,-16*t,3*t,0)
    shoulders(-22*t,.008*t)
    for sign,side in [(1,'L'),(-1,'R')]:
        f=rig.data.bones['Foot.'+side];ankle=f.head_local.lerp(Vector((sign*.36,.05 if side=='R' else -.075,f.head_local.z)),t)
        u=rig.data.bones['Thigh.'+side];l=rig.data.bones['Shin.'+side]
        leg(side,ankle,sign*8*t,rest_pole(u,l).lerp(Vector((sign*.3,-1,0)).normalized(),t))
    for side in ['R','L']:
        b=rig.data.bones['Hand.'+side];au=rig.data.bones['UpperArm.'+side];al=rig.data.bones['ForeArm.'+side]
        goal=Vector((-.79,.48,.99)) if side=='R' else Vector((.27,-.62,1.095))
        pole=Vector((-.4,.4,-1)).normalized() if side=='R' else Vector((1,-.1,-1)).normalized()
        final_hd=Vector((-.12,.04,.10)) if side=='R' else Vector((-.16,0,.03))
        wrist=b.head_local.lerp(goal,t)
        if side=='L':
            control=Vector((.75,-.78,1.10))
            wrist=b.head_local*(1-t)**2+control*(2*t*(1-t))+goal*t*t
        arm(side,wrist,rest_pole(au,al).lerp(pole,t),(b.tail_local-b.head_local).lerp(final_hd,t))

def action_curves(action):
    return [fc for l in action.layers for s in l.strips for bag in s.channelbags for fc in bag.fcurves]

def key_pose(frame):
    for pb in rig.pose.bones:
        pb.scale=(1,1,1)
        pb.keyframe_insert(data_path='location',frame=frame,group=pb.name)
        pb.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=pb.name)
        pb.keyframe_insert(data_path='scale',frame=frame,group=pb.name)

def write_main_poses():
    a=bpy.data.actions[(BASE/'docs/working_action.txt').read_text()];rig.animation_data.action=a
    for label,frame,fn in [('Crouch',25,crouch),('ThrowReady',49,throw_ready)]:
        scene.frame_set(frame);fn(1);key_pose(frame)
    for fc in action_curves(a):
        for kp in fc.keyframe_points:kp.interpolation=next(i.identifier for i in kp.bl_rna.properties['interpolation'].enum_items if i.name=='Constant')
    scene.frame_set(1);scene.name='DD_RoundAthlete_Male_Rig_v002'
    return a

def make_ball():
    col=bpy.data.collections.get('DD_Preview_Props_NO_EXPORT')
    if col is None:col=bpy.data.collections.new('DD_Preview_Props_NO_EXPORT');scene.collection.children.link(col)
    ball=bpy.data.objects.get('DD_PREVIEW_ONLY_Ball_NO_EXPORT')
    if ball is None:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,radius=.13)
        ball=bpy.context.object;ball.name='DD_PREVIEW_ONLY_Ball_NO_EXPORT'
        for c in list(ball.users_collection):c.objects.unlink(ball)
        col.objects.link(ball)
        mat=bpy.data.materials.new('DD_PREVIEW_ONLY_Ball_Material');mat.use_nodes=True
        bsdf=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bsdf.inputs['Base Color'].default_value=(.95,.47,.04,1);bsdf.inputs['Roughness'].default_value=.5
        ball.data.materials.append(mat)
        for p in ball.data.polygons:p.use_smooth=True
    ball['export']=False;ball['purpose']='PREVIEW PROP ONLY. Attached to anatomical right hand, not a Unity release point.'
    scene.frame_set(49);bpy.context.view_layer.update()
    # Put the ball just above/outside the glove tip, with a small contact overlap.
    p=rig.pose.bones['Hand.R'];tip=p.tail.copy();world=Matrix.Translation(tip+Vector((-.065,.015,.09)))
    ball.parent=rig;ball.parent_type=next(i.identifier for i in ball.bl_rna.properties['parent_type'].enum_items if i.name=='Bone');ball.parent_bone='Hand.R'
    ball.matrix_world=world
    for f,hide in [(1,True),(25,True),(48,True),(49,False),(72,False),(73,True),(97,True)]:
        ball.hide_render=hide;ball.hide_viewport=hide
        ball.keyframe_insert(data_path='hide_render',frame=f);ball.keyframe_insert(data_path='hide_viewport',frame=f)
    scene.frame_set(1)
    return ball

def render_view(label,frame,view='ThreeQuarter',size=768):
    scene.frame_set(frame);bpy.context.view_layer.update()
    views={'Front':(0,-6,1.10),'Side':(-6,0,1.10),'ThreeQuarter':(-3.8,-6,2.4),'RearThreeQuarter':(-3.8,6,2.4)}
    scene.camera.location=views[view];scene.camera.rotation_euler=(Vector((0,0,1.02))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.camera.data.ortho_scale=2.8
    scene.render.resolution_x=size;scene.render.resolution_y=size;scene.render.resolution_percentage=100
    scene.render.filepath=str(BASE/'Previews'/f'Male_Rig_v002_{label}_{view}.png');bpy.ops.render.render(write_still=True)
    print('RENDERED',label,view)
