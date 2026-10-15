import bpy
import math
import json
from pathlib import Path
from mathutils import Vector

BASE = Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_v001')
BASE.mkdir(parents=True, exist_ok=True)
(BASE / 'Blender').mkdir(exist_ok=True)
(BASE / 'Previews').mkdir(exist_ok=True)
(BASE / 'docs').mkdir(exist_ok=True)

scene = bpy.data.scenes.new('DD_RoundAthlete_v001')
bpy.context.window.scene = scene
scene.unit_settings.system = next(i.identifier for i in scene.unit_settings.bl_rna.properties['system'].enum_items if i.name == 'Metric')
scene.unit_settings.scale_length = 1.0
model = bpy.data.collections.new('DD_RoundAthlete_Model')
studio = bpy.data.collections.new('DD_Preview_Studio')
scene.collection.children.link(model)
scene.collection.children.link(studio)
root = bpy.data.objects.new('DD_RoundAthlete_ROOT', None)
model.objects.link(root)
root.empty_display_size = .15
root['stage'] = 'v001 blockout: model and basic materials only'
root['scale_status'] = 'PROVISIONAL. No Unity prefab dimensions supplied or validated.'
root['axis_convention'] = 'Z up, front -Y; root at ground midpoint between feet. L/R are character anatomical sides.'
root['reference_primary'] = 'Preferences/Turquoise character trio in navy shorts.png'
root['reference_secondary'] = 'Preferences/Meshy_Front, Side, Back, ThreeQuarter, Below.png: volume guidance only'

def mat(name, rgb, rough=.65):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    # Palette is specified in sRGB and converted to scene-linear for the shader.
    c = tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in rgb)
    bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (*c, 1)
    bsdf.inputs['Roughness'].default_value = rough
    m.diffuse_color = (*c, 1)
    return m

turquoise = mat('DD_MAT_Turquoise', (.20, .75, .81), .56)
peach = mat('DD_MAT_FacePeach', (1.0, .69, .47))
nose_mat = mat('DD_MAT_NoseWarmPeach', (.94, .53, .34))
navy = mat('DD_MAT_ShortsNavy', (.065, .12, .23), .8)
waist_mat = mat('DD_MAT_WaistbandNavy', (.09, .17, .29), .8)
cream = mat('DD_MAT_HemCream', (.96, .90, .74), .8)
eye_mat = mat('DD_MAT_EyeInk', (.025, .075, .16), .45)
hair_mat = mat('DD_MAT_HairBrown', (.40, .22, .16), .7)
coral = mat('DD_MAT_HeadbandCoral', (1.0, .47, .32), .75)
floor_mat = mat('DD_MAT_PreviewFloor', (.86, .86, .82), .9)

def mesh_obj(name, verts, faces, material, collection=model, parent=True):
    me = bpy.data.meshes.new(name + '_Mesh')
    me.from_pydata(verts, [], faces)
    me.update()
    ob = bpy.data.objects.new(name, me)
    collection.objects.link(ob)
    if parent:
        ob.parent = root
    if material:
        me.materials.append(material)
    for p in me.polygons:
        p.use_smooth = True
    return ob

def ellipsoid(name, center, scale, material, tilt=0, seg=40, rings=24):
    verts = [(center[0], center[1], center[2] - scale[2])]
    faces = []
    for j in range(1, rings):
        a = -math.pi/2 + math.pi*j/rings
        for i in range(seg):
            b = 2*math.pi*i/seg
            x = scale[0]*math.cos(a)*math.cos(b)
            y = scale[1]*math.cos(a)*math.sin(b)
            verts.append((center[0]+x*math.cos(tilt)-y*math.sin(tilt), center[1]+x*math.sin(tilt)+y*math.cos(tilt), center[2]+scale[2]*math.sin(a)))
    top = len(verts)
    verts.append((center[0], center[1], center[2] + scale[2]))
    for i in range(seg):
        faces.append((0, 1+(i+1)%seg, 1+i))
    for j in range(rings-2):
        for i in range(seg):
            a = 1+j*seg+i
            b = 1+j*seg+(i+1)%seg
            faces.append((a,b,b+seg,a+seg))
    for i in range(seg):
        faces.append((top, 1+(rings-2)*seg+i, 1+(rings-2)*seg+(i+1)%seg))
    return mesh_obj(name, verts, faces, material)

# Smooth egg profile, shared by the face patch and the headband.
PROFILE = [(.69,.29,.24),(.74,.43,.34),(.86,.51,.395),(1.05,.535,.42),(1.27,.52,.41),(1.49,.48,.385),(1.67,.43,.35),(1.80,.335,.275),(1.89,.19,.16),(1.935,.001,.001)]
def profile(z):
    z = max(PROFILE[0][0], min(z, PROFILE[-1][0]))
    k = next((j for j in range(len(PROFILE)-1) if PROFILE[j+1][0] >= z), len(PROFILE)-2)
    p1,p2 = PROFILE[k],PROFILE[k+1]
    t = (z-p1[0])/(p2[0]-p1[0])
    out=[]
    for c in (1,2):
        p0=PROFILE[max(0,k-1)]; p3=PROFILE[min(len(PROFILE)-1,k+2)]
        m1=(p2[c]-p0[c])/(p2[0]-p0[0])
        m2=(p3[c]-p1[c])/(p3[0]-p1[0])
        d=p2[0]-p1[0]
        out.append((2*t**3-3*t*t+1)*p1[c]+(t**3-2*t*t+t)*d*m1+(-2*t**3+3*t*t)*p2[c]+(t**3-t*t)*d*m2)
    return out

N=80
verts=[]; faces=[]
for j in range(81):
    z=.85+(1.935-.85)*j/80
    rx,ry=profile(z)
    for i in range(N):
        a=2*math.pi*i/N
        verts.append((rx*math.cos(a),ry*math.sin(a),z))
for j in range(80):
    for i in range(N):
        a=j*N+i;b=j*N+(i+1)%N
        faces.append((a,b,b+N,a+N))
faces.extend([tuple(reversed(range(N))),tuple(80*N+i for i in range(N))])
body=mesh_obj('DD_Body_HeadTorso',verts,faces,turquoise)

def front_y(x,z,offset=.009):
    rx,ry=profile(z)
    return -ry*math.sqrt(max(.001,1-(x/rx)**2))-offset

# A rounded rectangular face panel conforming to the egg rather than a separate head.
perimeter=[]
for cx,cz,start in [(.23,1.665,0),(-.23,1.665,90),(-.23,1.335,180),(.23,1.335,270)]:
    for i in range(16):
        a=math.radians(start+i*90/15)
        perimeter.append((cx+.085*math.cos(a),cz+.085*math.sin(a)))
refined=[]
for a,b in zip(perimeter,perimeter[1:]+perimeter[:1]):
    steps=max(1,math.ceil(math.dist(a,b)/.012))
    for j in range(steps):
        t=j/steps
        refined.append((a[0]*(1-t)+b[0]*t,a[1]*(1-t)+b[1]*t))
perimeter=refined
verts=[(0,front_y(0,1.5),1.5)];faces=[]
K=len(perimeter)
for j in range(1,17):
    t=j/16
    for x,z in perimeter:
        x*=t; z=1.5+(z-1.5)*t
        verts.append((x,front_y(x,z),z))
for i in range(K): faces.append((0,1+i,1+(i+1)%K))
for j in range(15):
    for i in range(K):
        a=1+j*K+i;b=1+j*K+(i+1)%K
        faces.append((a,a+K,b+K,b))
face=mesh_obj('DD_Face_PeachPanel',verts,faces,peach)
solid=face.modifiers.new('Panel thickness', next(i.identifier for i in bpy.types.Modifier.bl_rna.properties['type'].enum_items if i.name == 'Solidify'))
solid.thickness=.009

for sign,side in [(1,'L'),(-1,'R')]:
    x=sign*.117;z=1.545
    eye=ellipsoid('DD_Face_Eye_'+side,(x,front_y(x,z)-.012,z),(.032,.023,.062),eye_mat)
    ellipsoid('DD_Face_Ear_'+side,(sign*.447,-.023,1.545),(.073,.048,.101),peach)
    ellipsoid('DD_Face_EarInset_'+side,(sign*.471,-.060,1.548),(.035,.014,.061),nose_mat)

# Blunt tapered wedge nose, with the tip toward the lower end as in the concept.
verts=[];faces=[]
for z,r,cy in [(1.36,.037,-.466),(1.37,.053,-.475),(1.40,.047,-.477),(1.51,.024,-.423),(1.56,.012,-.401),(1.565,.002,-.399)]:
    for i in range(40):
        a=2*math.pi*i/40
        verts.append((r*math.cos(a),cy+r*.80*math.sin(a),z))
for j in range(5):
    for i in range(40):
        a=j*40+i;b=j*40+(i+1)%40
        faces.append((a,b,b+40,a+40))
faces.extend([tuple(reversed(range(40))),tuple(200+i for i in range(40))])
mesh_obj('DD_Face_Nose',verts,faces,nose_mat)

def tube(name, coords, radius, material, cyclic=False, collection=model, parent=True):
    cu=bpy.data.curves.new(name+'_Curve','CURVE')
    cu.dimensions=next(i.identifier for i in cu.bl_rna.properties['dimensions'].enum_items if i.name=='3D')
    cu.resolution_u=16
    cu.bevel_depth=radius
    cu.bevel_resolution=4
    cu.use_fill_caps=True
    sp=cu.splines.new(next(i.identifier for i in bpy.types.Spline.bl_rna.properties['type'].enum_items if i.name=='Bézier'))
    sp.bezier_points.add(len(coords)-1)
    for p,co in zip(sp.bezier_points,coords):
        p.co=co
        auto=next(i.identifier for i in p.bl_rna.properties['handle_left_type'].enum_items if i.name=='Auto')
        p.handle_left_type=auto;p.handle_right_type=auto
    sp.use_cyclic_u=cyclic
    ob=bpy.data.objects.new(name,cu);collection.objects.link(ob)
    if parent:ob.parent=root
    cu.materials.append(material)
    # Editable mesh object, matching the requested object separation.
    dep=bpy.context.evaluated_depsgraph_get()
    me=bpy.data.meshes.new_from_object(ob.evaluated_get(dep))
    bpy.data.objects.remove(ob,do_unlink=True)
    result=bpy.data.objects.new(name,me)
    collection.objects.link(result)
    if parent:result.parent=root
    for p in me.polygons:p.use_smooth=True
    return result

for sign,side in [(1,'L'),(-1,'R')]:
    tube('DD_Arm_'+side,[(sign*.495,.015,1.265),(sign*.568,-.012,1.12),(sign*.627,-.034,.925),(sign*.648,-.050,.735)],.029,turquoise)
    ellipsoid('DD_Hand_'+side,(sign*.65,-.054,.665),(.055,.046,.081),turquoise)
    ellipsoid('DD_Hand_Thumb_'+side,(sign*.608,-.076,.681),(.026,.028,.044),turquoise)
    tube('DD_Leg_'+side,[(sign*.205,.012,.62),(sign*.235,.006,.395),(sign*.301,-.005,.043)],.029,turquoise)
    ellipsoid('DD_Foot_'+side,(sign*.322,-.057,.043),(.107,.064,.043),turquoise,tilt=sign*.22)

# Shorts shell: front/back panels meet at sides, crotch bridge leaves two leg openings.
U=80;V=20
def pants_point(u,t,front=True):
    zb=.565+.07*abs(u)**6+.065*math.exp(-(u/.16)**2)
    z=zb*(1-t)+.87*t
    x=(.40*(1-t)+.513*t)*u
    y=(.255*(1-t)+.404*t)*math.sqrt(max(0,1-u*u))
    return (x,-y if front else y,z)
verts=[];faces=[]
for fr in [True,False]:
    for j in range(V+1):
        for i in range(U+1):verts.append(pants_point(-1+2*i/U,j/V,fr))
stride=(V+1)*(U+1)
for s in range(2):
    for j in range(V):
        for i in range(U):
            a=s*stride+j*(U+1)+i
            q=(a,a+1,a+U+2,a+U+1)
            faces.append(q if s==0 else tuple(reversed(q)))
for i in range(36,44):faces.append((i+1,i,stride+i,stride+i+1))
pants=mesh_obj('DD_Shorts_Shell',verts,faces,navy)
# Weld coincident side vertices and recalculate outward normals for reliable shading.
import bmesh
bm=bmesh.new();bm.from_mesh(pants.data)
bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.0001)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
bm.to_mesh(pants.data);bm.free()
sol=pants.modifiers.new('Cloth shell thickness',next(i.identifier for i in bpy.types.Modifier.bl_rna.properties['type'].enum_items if i.name=='Solidify'))
sol.thickness=.009

def ribbon_ring(name, z_fn, rx_fn, ry_fn, halfheight, thickness, material):
    verts=[];faces=[]
    for i in range(128):
        a=2*math.pi*i/128
        for j in range(16):
            b=2*math.pi*j/16
            z=z_fn(a)+halfheight*math.sin(b)
            rx=rx_fn(z)+thickness*math.cos(b)
            ry=ry_fn(z)+thickness*math.cos(b)
            verts.append((rx*math.cos(a),ry*math.sin(a),z))
    for i in range(128):
        for j in range(16):
            faces.append((i*16+j,((i+1)%128)*16+j,((i+1)%128)*16+(j+1)%16,i*16+(j+1)%16))
    return mesh_obj(name,verts,faces,material)
ribbon_ring('DD_Shorts_Waistband',lambda a:.863,lambda z:.517,lambda z:.407,.033,.012,waist_mat)
for side,low,high in [('R',-1,-.1),('L',.1,1)]:
    us=[low+(high-low)*i/40 for i in range(41)]
    coords=[pants_point(u,0,True) for u in us]+[pants_point(u,0,False) for u in reversed(us[1:-1])]
    tube('DD_Shorts_Hem_'+side,coords,.011,cream,True)

ribbon_ring('DD_Headband_Coral',lambda a:1.714-.027*math.sin(a),lambda z:profile(z)[0]+.010,lambda z:profile(z)[1]+.010,.055,.014,coral)

def tuft(name,base,height,lean,width,depth):
    verts=[];faces=[];ns=48;nr=32
    for j in range(nr+1):
        t=j/nr
        # A soft taper; thick lower-middle, rounded point, swept sideways and back.
        r=max(.0005,math.sin(math.pi*t)**.70)
        cx=base[0]+lean*t**1.2
        cy=base[1]+.10*t
        for i in range(ns):
            a=2*math.pi*i/ns
            verts.append((cx+width*r*math.cos(a),cy+depth*r*math.sin(a),base[2]+height*t))
    for j in range(nr):
        for i in range(ns):
            a=j*ns+i;b=j*ns+(i+1)%ns
            faces.append((a,b,b+ns,a+ns))
    faces.extend([tuple(reversed(range(ns))),tuple(nr*ns+i for i in range(ns))])
    return mesh_obj(name,verts,faces,hair_mat)
tuft('DD_Hair_Tuft_01',(.015,-.205,1.735),.325,.13,.095,.067)
tuft('DD_Hair_Tuft_02',(.19,-.175,1.73),.255,.10,.085,.063)

# Normalize the entire character to exactly 2 m, baking the scale into mesh vertices.
scale=2.0/2.06
for ob in model.objects:
    if ob.type=='MESH':
        for v in ob.data.vertices:v.co*=scale
        for mod in ob.modifiers:
            if hasattr(mod,'thickness'):mod.thickness*=scale
        ob.data.update()

# Recalculate all faces, including the conforming face patch.
for ob in model.objects:
    if ob.type=='MESH':
        bm=bmesh.new();bm.from_mesh(ob.data)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(ob.data);bm.free()

# Neutral studio is separate from the model collection.
floor=mesh_obj('DD_Preview_Ground',[(-200,-200,-.004),(200,-200,-.004),(200,200,-.004),(-200,200,-.004)],[(0,1,2,3)],floor_mat,studio,False)
world=bpy.data.worlds.new('DD_Preview_World')
world.use_nodes=True
background=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND')
background.inputs['Color'].default_value=(.72,.77,.82,1)
background.inputs['Strength'].default_value=.4
scene.world=world
def aim(ob,point):ob.rotation_euler=(Vector(point)-ob.location).to_track_quat('-Z','Y').to_euler()
area_type=next(i.identifier for i in bpy.types.Light.bl_rna.properties['type'].enum_items if i.name=='Area')
for name,location,power,size in [('Key',(-3,-4,5),450,4),('Fill',(3,-2,3),260,3),('Rim',(1,3,4),500,3)]:
    data=bpy.data.lights.new('DD_Preview_'+name,area_type)
    data.energy=power;data.shape=next(i.identifier for i in data.bl_rna.properties['shape'].enum_items if i.name=='Disk');data.size=size
    ob=bpy.data.objects.new('DD_Preview_'+name,data);studio.objects.link(ob);ob.location=location;aim(ob,(0,0,1))
camdata=bpy.data.cameras.new('DD_Preview_Camera')
camdata.type=next(i.identifier for i in camdata.bl_rna.properties['type'].enum_items if i.name=='Orthographic')
camdata.ortho_scale=2.48
camera=bpy.data.objects.new('DD_Preview_Camera',camdata);studio.objects.link(camera)
camera.location=(3,-5,2.6);aim(camera,(0,0,1.0));scene.camera=camera
scene.render.resolution_x=1024;scene.render.resolution_y=1024;scene.render.resolution_percentage=100
scene.render.image_settings.file_format=next(i.identifier for i in scene.render.image_settings.bl_rna.properties['file_format'].enum_items if i.name.startswith('PNG'))
scene.render.film_transparent=False
scene.render.image_settings.color_mode=next(i.identifier for i in scene.render.image_settings.bl_rna.properties['color_mode'].enum_items if i.name=='RGB')
if hasattr(scene,'eevee') and hasattr(scene.eevee,'taa_render_samples'):scene.eevee.taa_render_samples=64

# Put the model in a useful opening viewport.
bpy.context.view_layer.update()
for ob in bpy.context.selected_objects:ob.select_set(False)
body.select_set(True);bpy.context.view_layer.objects.active=body
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_distance=3.6
            area.spaces.active.region_3d.view_location=(0,0,1)
            area.spaces.active.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
            area.spaces.active.clip_end=1000
            area.spaces.active.shading.color_type=next(i.identifier for i in area.spaces.active.shading.bl_rna.properties['color_type'].enum_items if i.name=='Material')
            area.spaces.active.overlay.show_extras=False

print('CREATED',len([o for o in model.objects if o.type=='MESH']),'model meshes')
print('Scene:',scene.name,'engine:',scene.render.engine)
print('Staging:',str(BASE))
