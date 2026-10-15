import bpy
import bmesh
import math
from pathlib import Path
from mathutils import Vector, Matrix

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_v002')
for sub in ['Blender','Previews','docs']:(BASE/sub).mkdir(parents=True,exist_ok=True)
scene=bpy.context.scene
root=bpy.data.objects['DD_RoundAthlete_ROOT']
assert root.get('revision') != 'v002', 'Revision already applied; use saved v001 as the baseline.'
S=2.0/2.06
OLD=[(.69,.29,.24),(.74,.43,.34),(.86,.51,.395),(1.05,.535,.42),(1.27,.52,.41),(1.49,.48,.385),(1.67,.43,.35),(1.80,.335,.275),(1.89,.19,.16),(1.935,.001,.001)]
NEW=[(.69,.29,.24),(.74,.43,.34),(.86,.51,.395),(1.035,.55,.495),(1.245,.555,.555),(1.455,.515,.515),(1.65,.44,.415),(1.80,.335,.285),(1.89,.19,.16),(1.935,.001,.001)]

def profile(z,table=NEW):
    z=max(table[0][0],min(z,table[-1][0]))
    k=next((j for j in range(len(table)-1) if table[j+1][0]>=z),len(table)-2)
    p0=table[max(0,k-1)];p1=table[k];p2=table[k+1];p3=table[min(len(table)-1,k+2)]
    t=(z-p1[0])/(p2[0]-p1[0]);d=p2[0]-p1[0]
    out=[]
    for c in [1,2]:
        m1=(p2[c]-p0[c])/(p2[0]-p0[0]);m2=(p3[c]-p1[c])/(p3[0]-p1[0])
        out.append((2*t**3-3*t*t+1)*p1[c]+(t**3-2*t*t+t)*d*m1+(-2*t**3+3*t*t)*p2[c]+(t**3-t*t)*d*m2)
    return out

def front_y(x,z,table=NEW):
    rx,ry=profile(z,table)
    return -ry*math.sqrt(max(.001,1-(x/rx)**2))

def replace(name,verts,faces):
    ob=bpy.data.objects[name]
    old=ob.data
    me=bpy.data.meshes.new(name+'_v002_Mesh')
    me.from_pydata([tuple(S*x for x in p) for p in verts],[],faces)
    for m in old.materials:me.materials.append(m)
    bm=bmesh.new();bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(me);bm.free()
    for p in me.polygons:p.use_smooth=True
    ob.data=me
    if old.users==0:bpy.data.meshes.remove(old)
    me.update()
    return ob

def ellipsoid(name,center,radii,pear=0,rotate_y=0):
    ns=48;nr=32;v=[(center[0],center[1],center[2]-radii[2])];f=[]
    rot=Matrix.Rotation(rotate_y,3,'Y')
    for j in range(1,nr):
        a=-math.pi/2+math.pi*j/nr
        for i in range(ns):
            b=2*math.pi*i/ns
            p=rot@Vector((radii[0]*math.cos(a)*math.cos(b)*(1-pear*math.sin(a)),radii[1]*math.cos(a)*math.sin(b)*(1-pear*math.sin(a)),radii[2]*math.sin(a)))
            v.append(tuple(Vector(center)+p))
    top=len(v);v.append(tuple(Vector(center)+rot@Vector((0,0,radii[2]))))
    # The bottom pole is rotated as well for the glove thumb.
    v[0]=tuple(Vector(center)+rot@Vector((0,0,-radii[2])))
    for i in range(ns):f.append((0,1+(i+1)%ns,1+i))
    for j in range(nr-2):
        for i in range(ns):
            a=1+j*ns+i;b=1+j*ns+(i+1)%ns
            f.append((a,b,b+ns,a+ns))
    for i in range(ns):f.append((top,1+(nr-2)*ns+i,1+(nr-2)*ns+(i+1)%ns))
    return replace(name,v,f)

# Fuller, continuously curved sagittal silhouette; waist dimensions remain compatible with the shorts.
for name in ['DD_Body_HeadTorso','DD_Headband_Coral']:
    ob=bpy.data.objects[name]
    for v in ob.data.vertices:
        x,y,z=v.co/S
        ox,oy=profile(z,OLD);nx,ny=profile(z,NEW)
        # Keep the headband's offset/thickness instead of scaling it with the torso.
        if name=='DD_Headband_Coral':
            a=math.atan2(y/oy,x/ox)
            v.co.x=(x+(nx-ox)*math.cos(a))*S
            v.co.y=(y+(ny-oy)*math.sin(a))*S
        else:
            v.co.x=x*nx/ox*S;v.co.y=y*ny/oy*S
    ob.data.update()

# Move facial features to the revised shell, retaining their volume and relationship to the panel.
for name in ['DD_Face_Nose','DD_Face_Eye_L','DD_Face_Eye_R']:
    ob=bpy.data.objects[name]
    for v in ob.data.vertices:
        x,y,z=v.co/S
        v.co.y=(y+front_y(x,z,NEW)-front_y(x,z,OLD))*S
    ob.data.update()

for side in ['L','R']:
    for part in ['Ear','EarInset']:
        ob=bpy.data.objects['DD_Face_'+part+'_'+side]
        for v in ob.data.vertices:
            x,y,z=v.co/S
            ox,oy=profile(z,OLD);nx,ny=profile(z,NEW)
            v.co.x=x*nx/ox*S;v.co.y=y*ny/oy*S
        ob.data.update()
    # Shift only the shoulder region outward so it still emerges cleanly from the fuller body.
    ob=bpy.data.objects['DD_Arm_'+side];sign=1 if side=='L' else -1
    for v in ob.data.vertices:
        z=v.co.z/S;t=max(0,min(1,(z-1.02)/.245))
        v.co.x+=sign*.040*(t*t*(3-2*t))*S
    ob.data.update()

# Wide peach panel with a shallow curved top and a broad U-shaped lower contour.
segments=[
    ((-.355,1.690),(-.15,1.775),(.15,1.775),(.355,1.690)),
    ((.355,1.690),(.39,1.60),(.415,1.49),(.405,1.39)),
    ((.405,1.39),(.405,1.335),(.37,1.30),(.30,1.29)),
    ((.30,1.29),(.14,1.26),(-.14,1.26),(-.30,1.29)),
    ((-.30,1.29),(-.37,1.30),(-.405,1.335),(-.405,1.39)),
    ((-.405,1.39),(-.415,1.49),(-.39,1.60),(-.355,1.690))]
boundary=[]
for p0,p1,p2,p3 in segments:
    for i in range(40):
        t=i/40
        boundary.append(tuple((1-t)**3*p0[k]+3*(1-t)**2*t*p1[k]+3*(1-t)*t*t*p2[k]+t**3*p3[k] for k in range(2)))
center=(0,1.515);v=[(0,front_y(0,center[1])-.009,center[1])];f=[];ns=len(boundary);nr=24
for j in range(1,nr+1):
    t=j/nr
    for x,z in boundary:
        x*=t;z=center[1]+t*(z-center[1])
        v.append((x,front_y(x,z)-.009,z))
for i in range(ns):f.append((0,1+i,1+(i+1)%ns))
for j in range(nr-1):
    for i in range(ns):
        a=1+j*ns+i;b=1+j*ns+(i+1)%ns
        f.append((a,a+ns,b+ns,b))
replace('DD_Face_PeachPanel',v,f)

for sign,side in [(1,'L'),(-1,'R')]:
    # Larger mitten/boxing-glove mass, narrowing toward the wrist, with a distinct inward thumb.
    ellipsoid('DD_Hand_'+side,(sign*.660,-.058,.645),(.081,.069,.106),pear=.18)
    ellipsoid('DD_Hand_Thumb_'+side,(sign*.590,-.066,.675),(.035,.040,.057),pear=.06,rotate_y=-sign*.35)
    # Long foot axis points forward (-Y), with ankle anchored near the heel and sole on Z=0.
    ellipsoid('DD_Foot_'+side,(sign*.301,-.10,.045),(.066,.140,.045))

scene.name='DD_RoundAthlete_v002'
root['revision']='v002'
root['stage']='v002 blockout: larger glove hands, forward feet, fuller egg profile, wider curved face'
root['revision_reference']='User attached hand crop, front/three-quarter and side Meshy screenshots on 2026-10-16'
root['foot_forward']='-Y, parallel to character face; long foot axis aligned with -Y'
root['provisional_height_m']=2.0
bpy.context.view_layer.update()
body=bpy.data.objects['DD_Body_HeadTorso']
for ob in bpy.context.selected_objects:ob.select_set(False)
body.select_set(True);bpy.context.view_layer.objects.active=body
scene.camera.location=(3.8,-6,2.6)
scene.camera.rotation_euler=(Vector((0,0,1))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':area.spaces.active.region_3d.view_rotation=scene.camera.rotation_euler.to_quaternion()
scene.render.filepath='//../Previews/DD_RoundAthlete_v002_ThreeQuarter.png'
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_v002.blend'))
print('v002 checkpoint saved',bpy.data.filepath)
print('Body dimensions',tuple(round(v,4) for v in body.dimensions))
print('Face dimensions',tuple(round(v,4) for v in bpy.data.objects['DD_Face_PeachPanel'].dimensions))
