import bpy
import bmesh
import math
import json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Female_v001')
scene=bpy.context.scene
root=bpy.data.objects['DD_RoundAthlete_ROOT']
model=bpy.data.collections['DD_RoundAthlete_Model']
assert not bpy.data.objects.get('DD_Female_Skirt_Pleats'), 'Female additions already exist.'
source=json.loads((BASE/'docs/Female_v001_source_audit.json').read_text(encoding='utf-8'))
target_height=source['height_m']
hairmat=bpy.data.objects['DD_Hair_Tuft_01'].data.materials[0]
coral=bpy.data.objects['DD_Headband_Coral'].data.materials[0]
navy=bpy.data.objects['DD_Shorts_Shell'].data.materials[0]
cream=bpy.data.objects['DD_Shorts_Hem_L'].data.materials[0]
ink=bpy.data.objects['DD_Face_Eye_L'].data.materials[0]

def subgroup(name):
    col=bpy.data.collections.new(name);model.children.link(col);return col
haircol=subgroup('DD_Female_Hair')
skirtcol=subgroup('DD_Female_Skirt')
lashcol=subgroup('DD_Female_Lashes')
innercol=subgroup('DD_Female_InnerShorts')
for name in ['DD_Shorts_Shell','DD_Shorts_Hem_L','DD_Shorts_Hem_R']:
    ob=bpy.data.objects[name];innercol.objects.link(ob)
    for col in list(ob.users_collection):
        if col!=innercol:col.objects.unlink(ob)
    ob['role']='Original approved shorts retained underneath the skirt; unchanged geometry.'

def mesh_obj(name,verts,faces,mat,col,smooth=True):
    me=bpy.data.meshes.new(name+'_Mesh');me.from_pydata(verts,[],faces);me.materials.append(mat)
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
    for p in me.polygons:p.use_smooth=smooth
    me.update();ob=bpy.data.objects.new(name,me);col.objects.link(ob);ob.parent=root
    return ob

def catmull(points,t):
    n=len(points);a=min(n-2,int(t*(n-1)));u=t*(n-1)-a
    p0=Vector(points[max(a-1,0)]);p1=Vector(points[a]);p2=Vector(points[a+1]);p3=Vector(points[min(a+2,n-1)])
    return .5*((2*p1)+(-p0+p2)*u+(2*p0-5*p1+4*p2-p3)*u*u+(-p0+3*p1-3*p2+p3)*u*u*u)

def interpolate(values,t):
    a=min(len(values)-2,int(t*(len(values)-1)));u=t*(len(values)-1)-a
    return values[a]*(1-u)+values[a+1]*u

def sweep(name,centers,widths,depths,mat,col,samples=56,sides=40):
    verts=[];faces=[]
    for j in range(samples+1):
        t=j/samples;c=catmull(centers,t)
        tangent=(catmull(centers,min(1,t+.001))-catmull(centers,max(0,t-.001))).normalized()
        # X stays the lateral axis, maintaining a soft, wide silhouette for hair.
        u=Vector((1,0,0));u=(u-tangent*u.dot(tangent)).normalized();v=tangent.cross(u).normalized()
        rx=max(.0004,interpolate(widths,t));ry=max(.0004,interpolate(depths,t))
        for i in range(sides):
            a=2*math.pi*i/sides;p=c+u*(rx*math.cos(a))+v*(ry*math.sin(a));verts.append(tuple(p))
    for j in range(samples):
        for i in range(sides):
            a=j*sides+i;b=j*sides+(i+1)%sides
            faces.append((a,b,b+sides,a+sides))
    faces.extend([tuple(reversed(range(sides))),tuple(samples*sides+i for i in range(sides))])
    return mesh_obj(name,verts,faces,mat,col)

# Hair cap follows the actual edited body mesh; no old body-generation script is used.
body=bpy.data.objects['DD_Body_HeadTorso']
selected=[p for p in body.data.polygons if all((body.matrix_world@body.data.vertices[i].co).z>=1.675 for i in p.vertices)]
indices=sorted({i for p in selected for i in p.vertices});mapping={old:new for new,old in enumerate(indices)}
verts=[]
for i in indices:
    v=body.data.vertices[i];co=body.matrix_world@v.co;normal=(body.matrix_world.to_3x3()@v.normal).normalized()
    verts.append(tuple(co+normal*.007))
faces=[tuple(mapping[i] for i in p.vertices) for p in selected]
cap=mesh_obj('DD_Female_Hair_CrownCap',verts,faces,hairmat,haircol)
cap['role']='Brown crown shell fitted to the current approved head, tucked behind headband.'

# Three soft, broad swept bangs; the band covers their roots.
sweep('DD_Female_Hair_Bang_01',[(-.22,-.30,1.70),(-.18,-.30,1.79),(-.07,-.21,1.89),(.06,-.12,1.92)],[.025,.115,.105,.003],[.020,.065,.060,.003],hairmat,haircol)
sweep('DD_Female_Hair_Bang_02',[(-.015,-.35,1.69),(.02,-.32,1.78),(.13,-.23,1.86),(.24,-.14,1.89)],[.025,.110,.095,.003],[.018,.063,.055,.003],hairmat,haircol)
sweep('DD_Female_Hair_Bang_03',[(.19,-.29,1.68),(.22,-.26,1.77),(.29,-.20,1.81),(.34,-.12,1.84)],[.020,.085,.065,.003],[.018,.055,.045,.003],hairmat,haircol)

# One high ponytail: thick at the top, drops behind the crown, then curls outward at the tip.
pony_centers=[(-.035,.16,1.79),(-.025,.305,1.855),(.005,.47,1.86),(.035,.56,1.72),(.055,.65,1.64),(.10,.75,1.67),(.12,.785,1.73)]
pony=sweep('DD_Female_Hair_HighPonytail',pony_centers,[.070,.105,.140,.125,.090,.045,.001],[.065,.105,.135,.115,.080,.037,.001],hairmat,haircol,samples=80)

def torus(name,center,axis,radius,tube,mat,col):
    axis=Vector(axis).normalized();u=Vector((1,0,0));u=(u-axis*u.dot(axis)).normalized();v=axis.cross(u).normalized()
    verts=[];faces=[];ns=72;nt=16
    for i in range(ns):
        a=2*math.pi*i/ns;radial=u*math.cos(a)+v*math.sin(a)
        for j in range(nt):
            b=2*math.pi*j/nt;p=Vector(center)+radial*(radius+tube*math.cos(b))+axis*tube*math.sin(b);verts.append(tuple(p))
    for i in range(ns):
        for j in range(nt):faces.append((i*nt+j,((i+1)%ns)*nt+j,((i+1)%ns)*nt+(j+1)%nt,i*nt+(j+1)%nt))
    return mesh_obj(name,verts,faces,mat,col)
tie=torus('DD_Female_Hair_Tie_Coral',(-.030,.305,1.852),(0,1,.5),.089,.018,coral,haircol)

# Hair alone is fitted within the approved total height; the approved character is never scaled.
hairmax=max(v.co.z for ob in haircol.objects for v in ob.data.vertices)
anchor=1.68;factor=(target_height-anchor)/(hairmax-anchor)
for ob in haircol.objects:
    for v in ob.data.vertices:v.co.z=anchor+(v.co.z-anchor)*factor
    ob.data.update()
for name in ['DD_Hair_Tuft_01','DD_Hair_Tuft_02','DD_Hair_Tuft_03']:
    old=bpy.data.objects.get(name)
    if old:bpy.data.objects.remove(old,do_unlink=True)

# Pleated skirt: a continuous cloth shell around the unchanged inner shorts.
# Each repeat has a broad face and a narrow inward fold. The pleats grow toward the hem.
PLEATS=12
phases=[0,.18,.36,.54,.72,.80,.86,.92]
N=PLEATS*len(phases)
angles=[];waves=[]
for k in range(PLEATS):
    for phase in phases:
        angles.append(2*math.pi*(k+phase)/PLEATS)
        waves.append(1 if phase<=.72 else (1-2*(phase-.72)/.14 if phase<=.86 else -1+2*(phase-.86)/.14))
topz=.840;bottomz=.515
def skirt_point(i,t,extra=0):
    a=angles[i];amp=.0005+.0165*t**1.15
    rx=.511+(.566-.511)*t+amp*waves[i]+extra
    ry=.472+(.535-.472)*t+amp*waves[i]+extra
    x=rx*math.cos(a);y=ry*math.sin(a);z=topz+(bottomz-topz)*t
    # A subtle local cloth recess leaves clearance for the approved inward thumbs.
    recess=.024*math.exp(-((y+.064)/.095)**2-((z-.655)/.065)**2-((abs(x)-.55)/.09)**2)
    x-=math.copysign(recess,x)
    return (x,y,z)
verts=[];faces=[];R=10
for j in range(R+1):
    for i in range(N):verts.append(skirt_point(i,j/R))
for j in range(R):
    for i in range(N):
        a=j*N+i;b=j*N+(i+1)%N;faces.append((a,b,b+N,a+N))
skirt=mesh_obj('DD_Female_Skirt_Pleats',verts,faces,navy,skirtcol,smooth=False)
solid_type=next(i.identifier for i in bpy.types.Modifier.bl_rna.properties['type'].enum_items if i.name=='Solidify')
sol=skirt.modifiers.new('Editable cloth thickness',solid_type);sol.thickness=.006;sol.offset=-1
skirt['pleat_count']=PLEATS;skirt['role']='Outer pleated skirt; original shorts remain underneath.'

# A separate cream strip follows every pleat exactly.
verts=[];faces=[]
for t in [.945,1.0]:
    for i in range(N):verts.append(skirt_point(i,t,.002))
for i in range(N):faces.append((i,(i+1)%N,(i+1)%N+N,i+N))
hem=mesh_obj('DD_Female_Skirt_HemCream',verts,faces,cream,skirtcol,smooth=False)
sol=hem.modifiers.new('Hem thickness',solid_type);sol.thickness=.007;sol.offset=-1

def body_bvh(ob):
    verts=[ob.matrix_world@v.co for v in ob.data.vertices]
    faces=[list(p.vertices) for p in ob.data.polygons]
    return BVHTree.FromPolygons(verts,faces,all_triangles=False)

# Two small, editable Bezier lashes on the outer upper edge of each actual current eye.
for sign,side in [(1,'L'),(-1,'R')]:
    eye=bpy.data.objects['DD_Face_Eye_'+side];pts=[eye.matrix_world@v.co for v in eye.data.vertices]
    low=Vector([min(p[i] for p in pts) for i in range(3)]);high=Vector([max(p[i] for p in pts) for i in range(3)])
    center=(low+high)/2;rx=(high.x-low.x)/2;rz=(high.z-low.z)/2
    bvh=body_bvh(eye)
    cu=bpy.data.curves.new('DD_Female_Lashes_'+side+'_Curves','CURVE')
    cu.dimensions=next(i.identifier for i in cu.bl_rna.properties['dimensions'].enum_items if i.name=='3D')
    cu.resolution_u=16;cu.bevel_depth=.0033;cu.bevel_resolution=3;cu.use_fill_caps=True;cu.materials.append(ink)
    for xf,zf,dx,dz in [(.55,.65,.026,.020),(.82,.32,.028,.010)]:
        x=center.x+sign*xf*rx;z=center.z+zf*rz
        hit,normal,index,distance=bvh.ray_cast(Vector((x,-3,z)),Vector((0,1,0)))
        assert hit is not None,'Lash attachment misses current eye'
        start=hit+Vector((0,-.001,0))
        coords=[start,start+Vector((sign*dx*.65,-.002,dz*.20)),start+Vector((sign*dx,-.001,dz))]
        sp=cu.splines.new(next(i.identifier for i in bpy.types.Spline.bl_rna.properties['type'].enum_items if i.name=='Bézier'));sp.bezier_points.add(2)
        for p,co in zip(sp.bezier_points,coords):
            p.co=co;auto=next(i.identifier for i in p.bl_rna.properties['handle_left_type'].enum_items if i.name=='Auto');p.handle_left_type=auto;p.handle_right_type=auto
        sp.bezier_points[-1].radius=.55
    ob=bpy.data.objects.new('DD_Female_Lashes_'+side,cu);lashcol.objects.link(ob);ob.parent=root

scene.name='DD_RoundAthlete_Female_v001'
root['variant']='Female_v001'
root['stage']='Female standing blockout: approved live geometry retained; swept bangs, high ponytail, lashes, pleated skirt over inner shorts'
root['source_saved_before_edit']=source['source_path']
root['reference_primary']='Preferences/Three-pose round athlete in navy skort.png'
root['hair_lock_count']=3
root['approved_height_m']=target_height
root['scope']='One standing character, model and basic materials only. No rig or animation.'
bpy.context.view_layer.update()
for ob in bpy.context.selected_objects:ob.select_set(False)
skirt.select_set(True);bpy.context.view_layer.objects.active=skirt
scene.render.filepath='//../Previews/Female_v001_ThreeQuarter.png'
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Female_v001.blend'))
print('FEMALE_VARIANT_CREATED')
print('Approved height',target_height,'new hair Z factor',factor)
print('Hair parts',[o.name for o in haircol.objects])
