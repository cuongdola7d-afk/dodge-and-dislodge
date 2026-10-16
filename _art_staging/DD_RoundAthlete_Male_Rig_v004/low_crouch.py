import bpy, math, json
from pathlib import Path
from mathutils import Vector, Matrix, Quaternion
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v004')
scene=bpy.context.scene;rig=bpy.data.objects['DD_Armature']

def segment(name,head,tail):
    pb=rig.pose.bones[name];rest=pb.bone;head=Vector(head)
    q=(rest.tail_local-rest.head_local).rotation_difference(Vector(tail)-head)@rest.matrix_local.to_quaternion()
    pb.matrix=Matrix.Translation(head)@q.to_matrix().to_4x4();bpy.context.view_layer.update()

def transform(name,head,q):
    pb=rig.pose.bones[name]
    pb.matrix=Matrix.Translation(Vector(head))@q.to_matrix().to_4x4()@pb.bone.matrix_local.to_quaternion().to_matrix().to_4x4();bpy.context.view_layer.update()

def skin(name):
    pb=rig.pose.bones[name];return pb.matrix@pb.bone.matrix_local.inverted()

def solve(a,b,l1,l2,pole):
    a=Vector(a);b=Vector(b);d=b-a;length=d.length;direction=d/length
    assert abs(l1-l2)<length<l1+l2,(length,l1+l2)
    p=Vector(pole);p-=direction*p.dot(direction);p.normalize()
    along=(l1*l1-l2*l2+length*length)/(2*length)
    return a+direction*along+p*math.sqrt(max(0,l1*l1-along*along))

def limb(upper,lower,end,target,pole,direction):
    a=rig.pose.bones[upper].head.copy();u=rig.data.bones[upper];l=rig.data.bones[lower]
    joint=solve(a,target,u.length,l.length,pole)
    segment(upper,a,joint);segment(lower,joint,target)
    segment(end,target,Vector(target)+Vector(direction).normalized()*rig.data.bones[end].length)

def pose(drop=.42,lean=20,hip_tuck=10,foot_x=.40,foot_y=-.02,pole_x=1.25,pole_y=-1.0,body_y=.02,log=True):
    if rig.animation_data.action.name!='DD_Rig_TestPoses_v004_ONLY':
        new=bpy.data.actions.get('DD_Rig_TestPoses_v004_ONLY')
        if new is None:new=rig.animation_data.action.copy();new.name='DD_Rig_TestPoses_v004_ONLY';new.use_fake_user=True
        rig.animation_data.action=new
    scene.frame_set(25)
    for p in rig.pose.bones:p.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    h=rig.data.bones['Hips'];offset=Vector((0,body_y,-drop));q=Quaternion((1,0,0),math.radians(lean));transform('Hips',h.head_local+offset,q)
    q=Quaternion((1,0,0),math.radians(lean));transform('Spine',rig.pose.bones['Spine'].head.copy(),q)
    # Head inherits the same rigid lean; face keeps aim yaw and the egg is not squashed.
    hs=skin('Head')
    for sign,side in [(1,'L'),(-1,'R')]:
        b=rig.data.bones['Hip.'+side];head=rig.pose.bones[b.name].head.copy()
        tucked=Quaternion((0,1,0),math.radians(sign*hip_tuck))@(b.tail_local-b.head_local)
        segment(b.name,head,head+q@tucked)
        f=rig.data.bones['Foot.'+side];ankle=Vector((sign*foot_x,foot_y,f.head_local.z))
        toes=Quaternion((0,0,1),math.radians(sign*16))@(f.tail_local-f.head_local)
        limb('Thigh.'+side,'Shin.'+side,'Foot.'+side,ankle,(sign*pole_x,pole_y,0),toes)
        c=rig.data.bones['Clavicle.'+side];ch=hs@c.head_local;cd=(c.tail_local-c.head_local).copy();cd.z-=.018
        segment(c.name,ch,ch+hs.to_3x3()@cd.normalized()*c.length)
        wrist=Vector((.59,-.38,.58)) if side=='L' else Vector((-.54,-.46,.61))
        wrist.z-=drop-.32
        wrist.y-=max(0,lean-10)*.003
        hand=Vector((-.01,-.15,-.06)) if side=='L' else Vector((.05,-.15,-.05))
        limb('UpperArm.'+side,'ForeArm.'+side,'Hand.'+side,wrist,(sign*.45,-.4,-1),hand)
    for p in rig.pose.bones:
        assert max(abs(x-1) for x in p.scale)<1e-5
        p.keyframe_insert(data_path='location',frame=25,group=p.name);p.keyframe_insert(data_path='rotation_quaternion',frame=25,group=p.name)
    scene.frame_set(25);bpy.context.view_layer.update()
    if log:print('JOINTS',[(s,list(rig.pose.bones['Thigh.'+s].head),list(rig.pose.bones['Shin.'+s].head),list(rig.pose.bones['Foot.'+s].head)) for s in ['L','R']])

def render(label='After',size=900):
    scene.frame_set(25)
    for view,loc in [('Front',(0,-6,1.05)),('Side',(-6,0,1.05)),('ThreeQuarter',(-3.5,-6,1.9))]:
        scene.camera.location=loc;scene.camera.rotation_euler=(Vector((0,0,.70))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=2.0
        scene.render.resolution_x=size;scene.render.resolution_y=size;scene.render.filepath=str(BASE/'Previews'/f'Male_Rig_v004_Crouch_{label}_{view}.png')
        bpy.ops.render.render(write_still=True)
