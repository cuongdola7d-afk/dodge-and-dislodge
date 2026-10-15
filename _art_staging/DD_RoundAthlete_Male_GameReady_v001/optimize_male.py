import bpy
import bmesh
import math
import json
import hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_GameReady_v001')
SOURCE=Path('F:/Dodge&Dislodge/DodgeDislodge_Art/Blender/DD_RoundAthlete_v003.blend')
audit=json.loads((BASE/'docs/Male_GameReady_v001_before.json').read_text(encoding='utf-8'))
assert hashlib.sha256(SOURCE.read_bytes()).hexdigest()==audit['source_sha256']
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
scene=bpy.data.scenes[audit['scene']];bpy.context.window.scene=scene
model=bpy.data.collections[audit['export_collection']]
export_objects=[bpy.data.objects[r['name']] for r in audit['objects']]
source_bounds=[]
for ob in export_objects:source_bounds.extend(ob.matrix_world@v.co for v in ob.data.vertices)
source_min=[min(p[i] for p in source_bounds) for i in range(3)]
source_max=[max(p[i] for p in source_bounds) for i in range(3)]

CAMERAS={'Front':(0,-6,1),'Side':(6,0,1),'Back':(0,6,1),'ThreeQuarter':(3.8,-6,2.6)}
scene.render.resolution_x=1024;scene.render.resolution_y=1024;scene.render.resolution_percentage=100
scene.render.image_settings.file_format=next(i.identifier for i in scene.render.image_settings.bl_rna.properties['file_format'].enum_items if i.name.startswith('PNG'))
scene.render.image_settings.color_mode=next(i.identifier for i in scene.render.image_settings.bl_rna.properties['color_mode'].enum_items if i.name=='RGB')
cam=scene.camera
def render_views(stage):
    for label,location in CAMERAS.items():
        cam.location=location
        cam.rotation_euler=(Vector((0,0,1))-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(BASE/'Previews'/f'Male_GameReady_v001_{label}_{stage}.png')
        bpy.ops.render.render(write_still=True)
        print('PREVIEW_READY',stage,label,flush=True)

# These settings and all material datablocks are shared without changes between the render passes.
render_views('Before')

def geometry_hash(ob):
    payload={'vertices':[list(v.co) for v in ob.data.vertices],'polygons':[list(p.vertices) for p in ob.data.polygons]}
    return hashlib.sha256(json.dumps(payload,sort_keys=True).encode()).hexdigest()

def replace_mesh(ob,verts,faces):
    old=ob.data
    me=bpy.data.meshes.new(ob.name+'_GameReady_Mesh');me.from_pydata(verts,[],faces)
    for mat in old.materials:me.materials.append(mat)
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
    for p in me.polygons:p.use_smooth=True
    me.update();ob.data=me
    return old

def grid_ring_mesh(ob,major_indices,minor_indices,minor_count,closed_major=True):
    old=ob.data;verts=[tuple(old.vertices[i*minor_count+j].co) for i in major_indices for j in minor_indices]
    n=len(major_indices);s=len(minor_indices);faces=[]
    for i in range(n if closed_major else n-1):
        for j in range(s):
            faces.append((i*s+j,((i+1)%n)*s+j,((i+1)%n)*s+(j+1)%s,i*s+(j+1)%s))
    if not closed_major:faces.extend([tuple(reversed(range(s))),tuple((n-1)*s+j for j in range(s))])
    return replace_mesh(ob,verts,faces)

def adaptive_rings(ob,section_count,tolerance):
    verts=[v.co.copy() for v in ob.data.vertices];n=len(verts)//section_count
    rings=[verts[i*section_count:(i+1)*section_count] for i in range(n)]
    centers=[sum(r,Vector())/section_count for r in rings]
    rings.append(rings[0]);centers.append(centers[0]);distance=[0.0]
    for a,b in zip(centers,centers[1:]):distance.append(distance[-1]+(b-a).length)
    kept={0,n};stack=[(0,n)]
    while stack:
        lo,hi=stack.pop()
        if hi-lo<=1:continue
        span=distance[hi]-distance[lo];worst=-1;worst_index=None
        for i in range(lo+1,hi):
            t=(distance[i]-distance[lo])/span if span>1e-12 else (i-lo)/(hi-lo)
            error=max((rings[i][j]-rings[lo][j].lerp(rings[hi][j],t)).length_squared for j in range(section_count))
            if error>worst:worst=error;worst_index=i
        if worst>tolerance*tolerance:
            kept.add(worst_index);stack.extend([(lo,worst_index),(worst_index,hi)])
    return sorted(i for i in kept if i<n)

def ellipsoid_subsample(ob,segments,latitude_steps):
    old=ob.data
    assert len(old.vertices)==2+segments*(latitude_steps-1)
    segs=list(range(0,segments,2));lats=list(range(2,latitude_steps,2));s=len(segs)
    indices=[0]+[1+(lat-1)*segments+j for lat in lats for j in segs]+[len(old.vertices)-1]
    verts=[tuple(old.vertices[i].co) for i in indices];faces=[];top=len(verts)-1
    for j in range(s):faces.append((0,1+(j+1)%s,1+j))
    for i in range(len(lats)-1):
        for j in range(s):
            a=1+i*s+j;b=1+i*s+(j+1)%s;faces.append((a,b,b+s,a+s))
    for j in range(s):faces.append((top,1+(len(lats)-1)*s+j,1+(len(lats)-1)*s+(j+1)%s))
    return replace_mesh(ob,verts,faces)

def mesh_bvh(me):return BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[list(p.vertices) for p in me.polygons])
def deviation(old,new):
    old_tree=mesh_bvh(old);new_tree=mesh_bvh(new);max_dist=0.;sum_dist=0.;count=0
    for me,tree in [(old,new_tree),(new,old_tree)]:
        for p in list(me.vertices)+list(me.polygons):
            point=p.co if hasattr(p,'co') else p.center
            hit,normal,index,dist=tree.find_nearest(point)
            max_dist=max(max_dist,dist);sum_dist+=dist;count+=1
    return {'max_sampled_surface_distance_m':max_dist,'mean_sampled_surface_distance_m':sum_dist/count,'samples':count,'sampling':'Both directions: all vertices and polygon centers; not a continuous Hausdorff bound.'}

changes=[]
def record(ob,old,method,detail):
    check=deviation(old,ob.data)
    assert check['max_sampled_surface_distance_m']<.0015,(ob.name,check)
    bm=bmesh.new();bm.from_mesh(ob.data)
    boundary=sum(e.is_boundary for e in bm.edges);nonmanifold=sum(not e.is_manifold for e in bm.edges)
    degenerate=sum(f.calc_area()<1e-12 for f in bm.faces);volume=bm.calc_volume(signed=True);bm.free()
    assert nonmanifold==0 and degenerate==0 and volume>0,(ob.name,nonmanifold,degenerate,volume)
    old.calc_loop_triangles();ob.data.calc_loop_triangles()
    changes.append({'name':ob.name,'method':method,'detail':detail,'before_triangles':len(old.loop_triangles),'after_triangles':len(ob.data.loop_triangles),'deviation':check,'boundary_edges':boundary,'nonmanifold_edges':nonmanifold,'degenerate_faces':degenerate})
    print('OPTIMIZED',ob.name,len(old.loop_triangles),len(ob.data.loop_triangles),'distance_mm',check['max_sampled_surface_distance_m']*1000,flush=True)
    if old.users==0:bpy.data.meshes.remove(old)

for name in ['DD_Shorts_Hem_L','DD_Shorts_Hem_R']:
    ob=bpy.data.objects[name];assert len(ob.data.vertices)==15360
    keep=adaptive_rings(ob,12,.00035)
    old=grid_ring_mesh(ob,keep,list(range(12)),12)
    record(ob,old,'Adaptive longitudinal ring reduction','Preserve all 12 cross-section vertices; keep actual approved positions; 0.35 mm interpolation tolerance. '+str(len(keep))+' of 1280 rings retained.')

for name in ['DD_Shorts_Waistband','DD_Headband_Coral']:
    ob=bpy.data.objects[name];assert len(ob.data.vertices)==128*16
    old=grid_ring_mesh(ob,list(range(0,128,2)),list(range(16)),16)
    record(ob,old,'Structured ring reduction','128 to 64 circumferential rings; all 16 profile vertices retained.')

for name in ['DD_Face_EarInset_L','DD_Face_EarInset_R']:
    ob=bpy.data.objects[name];old=ellipsoid_subsample(ob,40,24)
    record(ob,old,'Structured surface reduction','20 circumferential samples and 12 latitude steps; retain actual source positions and poles.')

for name in ['DD_Hand_Thumb_L','DD_Hand_Thumb_R']:
    ob=bpy.data.objects[name];old=ellipsoid_subsample(ob,48,32)
    record(ob,old,'Structured surface reduction','24 circumferential samples and 16 latitude steps; retain approved bend and poles.')

for name in ['DD_Hair_Tuft_01','DD_Hair_Tuft_02','DD_Hair_Tuft_03']:
    ob=bpy.data.objects[name];assert len(ob.data.vertices)==41*48
    # Preserve all lengthwise profile samples, roots and tips; halve only radial tessellation.
    old=grid_ring_mesh(ob,list(range(41)),list(range(0,48,2)),48,False)
    record(ob,old,'Structured radial ring reduction','48 to 24 vertices around each cross-section; all 41 lengthwise rings retained.')

changed={r['name'] for r in changes}
dep=bpy.context.evaluated_depsgraph_get();rows=[];after_points=[]
for before in audit['objects']:
    ob=bpy.data.objects[before['name']]
    if ob.name not in changed:assert geometry_hash(ob)==before['geometry_sha256'],ob.name+' unexpectedly changed'
    assert [list(r) for r in ob.matrix_world]==before['transform'],ob.name+' transform changed'
    assert [m.name for m in ob.data.materials if m]==before['materials'],ob.name+' material changed'
    ev=ob.evaluated_get(dep);me=ev.to_mesh();me.calc_loop_triangles();after_points.extend(ev.matrix_world@v.co for v in me.vertices)
    rows.append({'name':ob.name,'before_triangles':before['triangles_evaluated'],'after_triangles':len(me.loop_triangles),'modified':ob.name in changed,'materials':before['materials']});ev.to_mesh_clear()
after_min=[min(p[i] for p in after_points) for i in range(3)];after_max=[max(p[i] for p in after_points) for i in range(3)]
assert max(abs(a-b) for a,b in zip(source_min+source_max,after_min+after_max))<1e-6,'Whole-character bounds changed'
assert hashlib.sha256(SOURCE.read_bytes()).hexdigest()==audit['source_sha256'],'Source file changed'
report={'source':str(SOURCE),'source_sha256':audit['source_sha256'],'export_collection':model.name,'export_mesh_count':len(rows),'before_triangles':sum(r['before_triangles'] for r in rows),'after_triangles':sum(r['after_triangles'] for r in rows),'changed_objects':changes,'unchanged_geometry_objects':[r['name'] for r in rows if not r['modified']],'objects':rows,'source_bounds_min_m':source_min,'source_bounds_max_m':source_max,'after_bounds_min_m':after_min,'after_bounds_max_m':after_max,'preview_cameras':CAMERAS,'render_resolution':[1024,1024],'bones':0,'scope':'Geometry optimization only; no rig, animation, Unity import or collider changes.','source_blender':bpy.app.version_string}
report['reduction_percent']=100*(1-report['after_triangles']/report['before_triangles'])
(BASE/'docs/Male_GameReady_v001_metrics.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
render_views('After')

scene.name='DD_RoundAthlete_Male_GameReady_v001'
root=bpy.data.objects['DD_RoundAthlete_ROOT'];root['revision']='Male_GameReady_v001';root['stage']=report['scope']
root['source_file']=str(SOURCE);root['export_mesh_count']=len(rows);root['triangles_before']=report['before_triangles'];root['triangles_after']=report['after_triangles']
root['export_collection']=model.name
manifest=bpy.data.texts.new('Male_GameReady_v001_EXPORT_MANIFEST');manifest.write('\n'.join(r['name'] for r in rows))
metrics=bpy.data.texts.new('Male_GameReady_v001_METRICS');metrics.write(json.dumps(report,indent=2))
for ob in scene.objects:ob.select_set(False)
for ob in export_objects:ob.hide_set(False);ob.select_set(True)
bpy.context.view_layer.objects.active=bpy.data.objects['DD_Body_HeadTorso']
scene.render.filepath='//../Previews/Male_GameReady_v001_ThreeQuarter_After.png'
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_GameReady_v001.blend'))
print('FINAL_TOTAL',report['before_triangles'],report['after_triangles'],report['reduction_percent'],flush=True)
