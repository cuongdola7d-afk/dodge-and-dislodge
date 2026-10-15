import bpy
import bmesh
import math
from pathlib import Path
from mathutils import Vector

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_v003')
S=2.0/2.06
scene=bpy.context.scene
root=bpy.data.objects['DD_RoundAthlete_ROOT']
assert root.get('revision')=='v002', 'Run this revision once from v002.'
baseline=bpy.data.collections['DD_v003_Baseline_Reference']
refs={o.name.rsplit('.',1)[0]:o for o in baseline.objects}
restored=['DD_Body_HeadTorso','DD_Face_PeachPanel','DD_Face_Eye_L','DD_Face_Eye_R','DD_Face_Nose']
for name in restored:
    live=bpy.data.objects[name];ref=refs[name]
    old=live.data
    live.data=ref.data.copy()
    live.matrix_basis=ref.matrix_basis.copy()
    if old.users==0:bpy.data.meshes.remove(old)

OLD=[(.69,.29,.24),(.74,.43,.34),(.86,.51,.395),(1.035,.55,.495),(1.245,.555,.555),(1.455,.515,.515),(1.65,.44,.415),(1.80,.335,.285),(1.89,.19,.16),(1.935,.001,.001)]
NEW=[(.69,.29,.24),(.74,.43,.38),(.86,.51,.465),(1.035,.55,.505),(1.245,.555,.520),(1.455,.515,.505),(1.65,.44,.460),(1.80,.335,.320),(1.89,.19,.18),(1.935,.001,.001)]

def profile(z,table):
    z=max(table[0][0],min(z,table[-1][0]))
    k=next((j for j in range(len(table)-1) if table[j+1][0]>=z),len(table)-2)
    p0=table[max(0,k-1)];p1=table[k];p2=table[k+1];p3=table[min(len(table)-1,k+2)]
    t=(z-p1[0])/(p2[0]-p1[0]);d=p2[0]-p1[0]
    out=[]
    for c in [1,2]:
        m1=(p2[c]-p0[c])/(p2[0]-p0[0]);m2=(p3[c]-p1[c])/(p3[0]-p1[0])
        out.append((2*t**3-3*t*t+1)*p1[c]+(t**3-2*t*t+t)*d*m1+(-2*t**3+3*t*t)*p2[c]+(t**3-t*t)*d*m2)
    return out

def front_y(x,z,table):
    rx,ry=profile(z,table)
    return -ry*math.sqrt(max(.001,1-(x/rx)**2))

# Keep a full shoulder and waist with only a modest middle bulge.
body=bpy.data.objects['DD_Body_HeadTorso']
for v in body.data.vertices:
    x,y,z=v.co/S
    v.co.y=y*profile(z,NEW)[1]/profile(z,OLD)[1]*S
body.data.update()

# Keep the approved broad face and feature shapes together on the revised shell.
for name in ['DD_Face_PeachPanel','DD_Face_Nose','DD_Face_Eye_L','DD_Face_Eye_R']:
    ob=bpy.data.objects[name]
    for v in ob.data.vertices:
        x,y,z=v.co/S
        v.co.y=(y+front_y(x,z,NEW)-front_y(x,z,OLD))*S
    ob.data.update()
for side in ['L','R']:
    for part in ['Ear','EarInset']:
        ob=bpy.data.objects['DD_Face_'+part+'_'+side]
        for v in ob.data.vertices:
            z=v.co.z/S
            v.co.y*=profile(z,NEW)[1]/profile(z,OLD)[1]
        ob.data.update()

ob=bpy.data.objects['DD_Headband_Coral']
for v in ob.data.vertices:
    x,y,z=v.co/S
    ox,oy=profile(z,OLD);nx,ny=profile(z,NEW)
    a=math.atan2(y/oy,x/ox)
    v.co.y=(y+(ny-oy)*math.sin(a))*S
ob.data.update()

# Match the shorts to the fuller waist, keeping their front silhouette and all limb geometry.
waist_ratio=profile(.863,NEW)[1]/profile(.863,OLD)[1]
for name in ['DD_Shorts_Shell','DD_Shorts_Waistband','DD_Shorts_Hem_L','DD_Shorts_Hem_R']:
    ob=bpy.data.objects[name]
    for v in ob.data.vertices:v.co.y*=waist_ratio
    ob.data.update()

hairmat=bpy.data.objects['DD_Hair_Tuft_01'].data.materials[0]
model=bpy.data.collections['DD_RoundAthlete_Model']
def tuft(name,base,height,lean,width,depth):
    verts=[];faces=[];ns=48;nr=40
    for j in range(nr+1):
        t=j/nr;r=max(.0005,math.sin(math.pi*t)**.70)
        cx=base[0]+lean*t**1.2;cy=base[1]+.12*t
        for i in range(ns):
            a=2*math.pi*i/ns
            verts.append(((cx+width*r*math.cos(a))*S,(cy+depth*r*math.sin(a))*S,(base[2]+height*t)*S))
    for j in range(nr):
        for i in range(ns):
            a=j*ns+i;b=j*ns+(i+1)%ns
            faces.append((a,b,b+ns,a+ns))
    faces.extend([tuple(reversed(range(ns))),tuple(nr*ns+i for i in range(ns))])
    me=bpy.data.meshes.new(name+'_v003_Mesh');me.from_pydata(verts,[],faces);me.materials.append(hairmat)
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
    for p in me.polygons:p.use_smooth=True
    ob=bpy.data.objects.get(name)
    if ob:
        old=ob.data;ob.data=me
        if old.users==0:bpy.data.meshes.remove(old)
    else:
        ob=bpy.data.objects.new(name,me);model.objects.link(ob);ob.parent=root
    me.update()
    return ob

# Three swept locks, based forward immediately behind the top of the coral band.
tuft('DD_Hair_Tuft_01',(-.155,-.290,1.715),.345,.120,.087,.075)
tuft('DD_Hair_Tuft_02',(.035,-.290,1.710),.290,.140,.085,.070)
tuft('DD_Hair_Tuft_03',(.215,-.265,1.700),.235,.130,.075,.065)

# Check the accepted limbs are byte-for-byte equivalent at vertex level to v002.
limb_names=[n for n in refs if n.startswith(('DD_Arm_','DD_Hand_','DD_Leg_','DD_Foot_'))]
unchanged=all(len(bpy.data.objects[n].data.vertices)==len(refs[n].data.vertices) and all((a.co-b.co).length<1e-8 for a,b in zip(bpy.data.objects[n].data.vertices,refs[n].data.vertices)) and bpy.data.objects[n].matrix_basis==refs[n].matrix_basis for n in limb_names)
assert unchanged,'Accepted limb geometry unexpectedly changed'
print('Accepted limbs unchanged:',len(limb_names))

# Restore the existing material instances on the five repaired objects.
for ob in model.objects:
    if ob.type=='MESH':
        for slot in ob.material_slots:
            if slot.material:
                name=slot.material.name.split('.')[0]
                mat=bpy.data.materials.get(name)
                if mat:slot.material=mat
for ob in list(baseline.objects):bpy.data.objects.remove(ob,do_unlink=True)
bpy.data.collections.remove(baseline)
for data in [bpy.data.objects,bpy.data.meshes,bpy.data.materials]:
    for item in list(data):
        if item.name.startswith('DD_') and item.users==0:data.remove(item)

scene.name='DD_RoundAthlete_v003';root['revision']='v003'
root['stage']='v003 blockout: balanced full side profile; three hair locks seated against headband; accidental edits repaired'
root['hair_lock_count']=3
root['revision_reference']='User attached balanced side silhouette and three-lock hair reference, 2026-10-16'
bpy.context.view_layer.update()
scene.camera.location=(3.8,-6,2.6);scene.camera.rotation_euler=(Vector((0,0,1))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath='//../Previews/DD_RoundAthlete_v003_ThreeQuarter.png'
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':area.spaces.active.region_3d.view_rotation=scene.camera.rotation_euler.to_quaternion()
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_v003.blend'))
print('Saved v003 checkpoint:',bpy.data.filepath)
print('Body dimensions:',tuple(round(v,4) for v in body.dimensions))
print('Waist depth factor:',waist_ratio)
