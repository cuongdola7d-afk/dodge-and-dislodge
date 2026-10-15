import bpy
import json
import math
import hashlib
from pathlib import Path
from mathutils import Vector,Matrix,Quaternion

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig')
ART=Path('F:/Dodge&Dislodge/DodgeDislodge_Art')
audit=json.loads((BASE/'docs/rig_source_audit.json').read_text(encoding='utf-8'))
assert Path(bpy.data.filepath).name=='DD_RoundAthlete_Male_GameReady_v001.blend'
assert not any(o.type=='ARMATURE' for o in bpy.context.scene.objects)
version=1
while (ART/'Blender'/f'DD_RoundAthlete_Male_Rig_v{version:03d}.blend').exists():version+=1
PREFIX=f'Male_Rig_v{version:03d}'
FILENAME=f'DD_RoundAthlete_Male_Rig_v{version:03d}.blend'
(BASE/'docs/target.json').write_text(json.dumps({'prefix':PREFIX,'filename':FILENAME,'version':version}),encoding='utf-8')
scene=bpy.context.scene;model=bpy.data.collections['DD_RoundAthlete_Model'];root=bpy.data.objects['DD_RoundAthlete_ROOT']
meshes=[bpy.data.objects[r['name']] for r in audit['objects']]
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender'/FILENAME))

rigcol=bpy.data.collections.new('DD_Rig_Export');model.children.link(rigcol)
data=bpy.data.armatures.new('DD_Generic_Skeleton')
rig=bpy.data.objects.new('DD_Armature',data);rigcol.objects.link(rig);rig.parent=root
rig.show_in_front=True
data.display_type=next(i.identifier for i in data.bl_rna.properties['display_type'].enum_items if i.name=='Octahedral')
for ob in scene.objects:ob.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
mode_items=bpy.ops.object.mode_set.get_rna_type().properties['mode'].enum_items
edit_mode=next(i.identifier for i in mode_items if i.name=='Edit Mode' and 'GPENCIL' not in i.identifier)
object_mode=next(i.identifier for i in mode_items if i.name=='Object Mode')
bpy.ops.object.mode_set(mode=edit_mode)
bones={}
def bone(name,head,tail,parent=None,connect=False):
    b=data.edit_bones.new(name);b.head=head;b.tail=tail
    if parent:b.parent=bones[parent];b.use_connect=connect
    b.use_deform=True;bones[name]=b
    return b
bone('Root',(0,0,0),(0,0,.15))
bone('Hips',(0,0,.64),(0,0,.83),'Root')
bone('Spine',(0,0,.83),(0,0,1.20),'Hips',True)
bone('Head',(0,0,1.20),(0,0,1.85),'Spine',True)
for sign,side in [(1,'L'),(-1,'R')]:
    shoulder=(sign*.5307,.0104,1.231)
    elbow=(sign*.594,-.027,.970)
    wrist=(sign*.6274,-.0473,.7173)
    hip=(sign*.2028,.0109,.5989)
    knee=(sign*.238,.0041,.3247)
    ankle=(sign*.29223,-.00485,.04175)
    bone('Clavicle.'+side,(sign*.35,.0104,1.231),shoulder,'Head')
    bone('UpperArm.'+side,shoulder,elbow,'Clavicle.'+side,True)
    bone('ForeArm.'+side,elbow,wrist,'UpperArm.'+side,True)
    bone('Hand.'+side,wrist,(sign*.640,-.056,.546),'ForeArm.'+side,True)
    bone('Hip.'+side,(0,0,.64),hip,'Hips')
    bone('Thigh.'+side,hip,knee,'Hip.'+side,True)
    bone('Shin.'+side,knee,ankle,'Thigh.'+side,True)
    bone('Foot.'+side,ankle,(sign*.29223,-.180,.04175),'Shin.'+side,True)
bpy.ops.object.mode_set(mode=object_mode)
quat_mode=next(i.identifier for i in rig.bl_rna.properties['rotation_mode'].enum_items if 'Quaternion' in i.name)
rig.rotation_mode=quat_mode
for pb in rig.pose.bones:pb.rotation_mode=quat_mode

def smooth(a,b,x):
    t=max(0,min(1,(x-a)/(b-a)));return t*t*(3-2*t)
def weights(name,co):
    x,y,z=co;side='L' if x>=0 else 'R'
    if name=='DD_Body_HeadTorso':
        t=smooth(1.035,1.20,z);return {'Spine':1-t,'Head':t}
    if name.startswith(('DD_Face_','DD_Hair_','DD_Headband_')):return {'Head':1}
    if name.startswith(('DD_Hand_','DD_Foot_')):
        return {('Hand.' if name.startswith('DD_Hand_') else 'Foot.')+side:1}
    if name.startswith('DD_Arm_'):
        hand=1-smooth(.710,.755,z);upper=smooth(.930,1.020,z);clav=smooth(1.160,1.230,z)
        return {'Hand.'+side:hand,'ForeArm.'+side:(1-hand)*(1-upper),'UpperArm.'+side:(1-hand)*upper*(1-clav),'Clavicle.'+side:(1-hand)*upper*clav}
    if name.startswith('DD_Leg_'):
        foot=1-smooth(.042,.090,z);thigh=smooth(.290,.370,z)
        return {'Foot.'+side:foot,'Shin.'+side:(1-foot)*(1-thigh),'Thigh.'+side:(1-foot)*thigh}
    if name=='DD_Shorts_Waistband':return {'Spine':1}
    if name.startswith('DD_Shorts_'):
        top=smooth(.690,.810,z);leg=smooth(.02,.14,abs(x))*(1-smooth(.580,.760,z))*(1-top)
        return {'Spine':top,'Hips':1-top-.50*leg,'Hip.'+side:.15*leg,'Thigh.'+side:.35*leg}
    raise RuntimeError('No binding rule for '+name)

armature_type=next(i.identifier for i in bpy.types.Modifier.bl_rna.properties['type'].enum_items if i.name=='Armature')
replace_weight_mode=next(i.identifier for i in bpy.types.VertexGroup.bl_rna.functions['add'].parameters['type'].enum_items if i.name=='Replace')
weight_rows=[]
for ob in meshes:
    assert len(ob.vertex_groups)==0,ob.name+' already has weights'
    groups={}
    for v in ob.data.vertices:
        w={k:val for k,val in weights(ob.name,ob.matrix_world@v.co).items() if val>1e-7}
        assert 1<=len(w)<=4
        total=sum(w.values())
        for name,value in w.items():
            vg=groups.get(name)
            if vg is None:vg=ob.vertex_groups.new(name=name);groups[name]=vg
            vg.add([v.index],value/total,replace_weight_mode)
    world=ob.matrix_world.copy();ob.parent=rig;ob.matrix_parent_inverse=Matrix.Identity(4);ob.matrix_world=world
    mod=ob.modifiers.new('DD Skin - Unity linear blend',armature_type);mod.object=rig
    mod.use_deform_preserve_volume=False
    unassigned=0;over4=0;max_influences=0;sum_error=0
    for v in ob.data.vertices:
        ws=[g.weight for g in v.groups if g.weight>1e-7]
        unassigned+=not ws;over4+=len(ws)>4;max_influences=max(max_influences,len(ws));sum_error=max(sum_error,abs(sum(ws)-1))
    assert unassigned==0 and over4==0 and sum_error<1e-6
    weight_rows.append({'object':ob.name,'vertices':len(ob.data.vertices),'unassigned':unassigned,'over_four':over4,'maximum_influences':max_influences,'max_sum_error':sum_error,'groups':list(groups)})

bpy.context.view_layer.update()
# Rest binding must reproduce all original vertices exactly in evaluated space, including old modifiers.
dep=bpy.context.evaluated_depsgraph_get();total_tri=0;rest_points=[]
for row in audit['objects']:
    ob=bpy.data.objects[row['name']]
    payload={'vertices':[list(v.co) for v in ob.data.vertices],'faces':[list(p.vertices) for p in ob.data.polygons]}
    assert hashlib.sha256(json.dumps(payload,sort_keys=True).encode()).hexdigest()==row['geometry_hash']
    assert [m.name for m in ob.data.materials if m]==row['materials']
    e=ob.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles();total_tri+=len(me.loop_triangles)
    rest_points.extend(e.matrix_world@v.co for v in me.vertices);e.to_mesh_clear()
assert total_tri==audit['triangles']

def reset():
    for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
def segment(name,head,tail):
    pb=rig.pose.bones[name];rest=pb.bone
    delta=(rest.tail_local-rest.head_local).rotation_difference(Vector(tail)-Vector(head))
    q=delta@rest.matrix_local.to_quaternion()
    pb.matrix=Matrix.Translation(Vector(head))@q.to_matrix().to_4x4()
    bpy.context.view_layer.update()
def solve_two(a,target,l1,l2,pole):
    a=Vector(a);target=Vector(target);delta=target-a;distance=delta.length
    assert abs(l1-l2)+1e-5<distance<l1+l2-1e-5,('Unreachable target',distance,l1,l2)
    direction=delta/distance;p=Vector(pole);p=(p-direction*p.dot(direction)).normalized()
    along=(l1*l1-l2*l2+distance*distance)/(2*distance)
    joint=a+direction*along+p*math.sqrt(max(0,l1*l1-along*along))
    return joint
def leg(side,target):
    a=rig.pose.bones['Thigh.'+side].head.copy()
    thigh=rig.data.bones['Thigh.'+side];shin=rig.data.bones['Shin.'+side]
    joint=solve_two(a,target,thigh.length,shin.length,(0,-1,0))
    segment('Thigh.'+side,a,joint);segment('Shin.'+side,joint,target)
    foot=rig.data.bones['Foot.'+side]
    segment('Foot.'+side,target,Vector(target)+(foot.tail_local-foot.head_local))
def arm(side,target,pole,hand_direction):
    a=rig.pose.bones['UpperArm.'+side].head.copy()
    upper=rig.data.bones['UpperArm.'+side];fore=rig.data.bones['ForeArm.'+side]
    joint=solve_two(a,target,upper.length,fore.length,pole)
    segment('UpperArm.'+side,a,joint);segment('ForeArm.'+side,joint,target)
    segment('Hand.'+side,target,Vector(target)+Vector(hand_direction).normalized()*rig.data.bones['Hand.'+side].length)
def body(offset=(0,0,0),lean_degrees=0):
    b=rig.data.bones['Hips'];offset=Vector(offset)
    segment('Hips',b.head_local+offset,b.tail_local+offset)
    sp=rig.pose.bones['Spine'];head=sp.head.copy()
    direction=Quaternion((1,0,0),math.radians(lean_degrees))@Vector((0,0,rig.data.bones['Spine'].length))
    segment('Spine',head,head+direction)

def pose(label):
    reset()
    if label=='Neutral':return
    if label=='Crouch':
        body((0,.04,-.25),14)
        for sign,side in [(1,'L'),(-1,'R')]:
            leg(side,rig.data.bones['Foot.'+side].head_local.copy())
            arm(side,(sign*.70,-.16,.59),(sign,0,.2),(sign*.02,-.03,-.17))
    elif label=='ThrowReady':
        body((0,0,0),6)
        arm('R',(-.69,.055,1.64),(-1,0,.25),(0,-.10,.13))
        arm('L',(.66,-.33,1.14),(1,0,.4),(0,-.17,-.02))
    elif label=='Step':
        body((0,0,0),3)
        leg('L',(.31,-.18,.12));leg('R',rig.data.bones['Foot.R'].head_local.copy())
        for sign,side in [(1,'L'),(-1,'R')]:
            target=rig.data.bones['Hand.'+side].head_local.copy();target.y+=.055 if side=='L' else -.09;target.z+=.045
            arm(side,target,(sign,0,.15),(sign*.01,-.02,-.17))

frames={'Neutral':1,'Crouch':25,'ThrowReady':49,'Step':73,'NeutralEnd':97}
for label,frame in frames.items():
    scene.frame_set(frame);pose('Neutral' if label=='NeutralEnd' else label)
    for pb in rig.pose.bones:
        pb.keyframe_insert(data_path='location',frame=frame,group=pb.name)
        pb.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=pb.name)
action=rig.animation_data.action;action.name='DD_Rig_TestPoses_ONLY'
action.use_fake_user=True
# Access both legacy and layered Action APIs without assuming an action layout.
curves=[]
if hasattr(action,'fcurves'):curves.extend(action.fcurves)
for layer in getattr(action,'layers',[]):
    for strip in layer.strips:
        for bag in getattr(strip,'channelbags',[]):curves.extend(bag.fcurves)
for fc in curves:
    for kp in fc.keyframe_points:
        kp.interpolation=next(i.identifier for i in kp.bl_rna.properties['interpolation'].enum_items if i.name=='Constant')
scene.frame_start=1;scene.frame_end=97
for label,frame in frames.items():scene.timeline_markers.new(label,frame=frame)
root_samples=[]
for frame in range(1,98):
    scene.frame_set(frame);pb=rig.pose.bones['Root']
    assert pb.location.length<1e-7 and abs(pb.rotation_quaternion.w-1)<1e-7 and Vector((pb.rotation_quaternion.x,pb.rotation_quaternion.y,pb.rotation_quaternion.z)).length<1e-7
    root_samples.append(frame)
scene.frame_set(1)
scene.name=FILENAME[:-6]
rig['rig_type']='FK, Unity Generic; no control-only bones or constraints; all 20 bones are export bones.'
rig['test_action']='DD_Rig_TestPoses_ONLY; static held test poses, not gameplay animation.'
rig['unity_skinning']='Linear blend, normalized weights, max 4 influences; no Blender-only preserve-volume mode.'
rig['reusable_names']='Root/Hips/Spine/Head plus Clavicle,UpperArm,ForeArm,Hand,Hip,Thigh,Shin,Foot with .L/.R suffix. Same base for female.'
root['revision']=PREFIX;root['scope']='Rig and Blender test poses only. No ragdoll or Unity changes.'
hierarchy=[{'name':b.name,'parent':b.parent.name if b.parent else None,'head':list(b.head_local),'tail':list(b.tail_local),'deform':b.use_deform} for b in rig.data.bones]
report={'prefix':PREFIX,'filename':FILENAME,'source':audit['source'],'source_hash':audit['source_hash'],'export_bones':len(rig.data.bones),'control_only_bones':0,'export_triangles':total_tri,'mesh_count':len(meshes),'weight_audit':weight_rows,'hierarchy':hierarchy,'test_action':action.name,'test_frames':frames,'action_curve_count':len(curves),'root_frames_checked':len(root_samples),'limitations':['Only Blender tested; Unity not tested.','No ragdoll physics or gameplay animation.','Extreme independent head rotation beyond these test poses is not validated.'],'poses':{}}
(BASE/'docs'/f'{PREFIX}_metrics.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender'/FILENAME))
print('RIG_CREATED',FILENAME,len(rig.data.bones),'export bones',total_tri,'triangles',len(curves),'action curves')
print('WEIGHTS',sum(r['unassigned'] for r in weight_rows),'unassigned',max(r['maximum_influences'] for r in weight_rows),'max influences')
