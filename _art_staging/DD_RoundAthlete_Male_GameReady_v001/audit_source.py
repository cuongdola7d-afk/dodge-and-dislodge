import bpy
import json
import hashlib
from pathlib import Path

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_GameReady_v001')
SOURCE=Path('F:/Dodge&Dislodge/DodgeDislodge_Art/Blender/DD_RoundAthlete_v003.blend')
for folder in ['Blender','Previews','docs']:(BASE/folder).mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
scene=bpy.data.scenes.get('DD_RoundAthlete_v003') or bpy.context.scene
bpy.context.window.scene=scene
model=bpy.data.collections['DD_RoundAthlete_Model']
dep=bpy.context.evaluated_depsgraph_get()
rows=[]
for ob in model.all_objects:
    if ob.type not in ['MESH','CURVE','SURFACE','FONT','META']:continue
    ev=ob.evaluated_get(dep);me=ev.to_mesh();me.calc_loop_triangles()
    pts=[ev.matrix_world@v.co for v in me.vertices]
    payload={'vertices':[list(v.co) for v in ob.data.vertices],'polygons':[list(p.vertices) for p in ob.data.polygons]} if ob.type=='MESH' else {}
    row={'name':ob.name,'type':ob.type,'vertices_base':len(ob.data.vertices) if ob.type=='MESH' else None,'faces_base':len(ob.data.polygons) if ob.type=='MESH' else None,'polygons_by_size':{},'vertices_evaluated':len(me.vertices),'triangles_evaluated':len(me.loop_triangles),'dimensions_m':[max(p[i] for p in pts)-min(p[i] for p in pts) for i in range(3)],'modifiers':[{'name':m.name,'type':m.type,'render':m.show_render,'viewport':m.show_viewport} for m in ob.modifiers],'materials':[m.name for m in ob.data.materials if m],'geometry_sha256':hashlib.sha256(json.dumps(payload,sort_keys=True).encode()).hexdigest(),'transform':[list(r) for r in ob.matrix_world]}
    for p in me.polygons:row['polygons_by_size'][str(len(p.vertices))]=row['polygons_by_size'].get(str(len(p.vertices)),0)+1
    if ob.type=='MESH' and ob.name.startswith(('DD_Shorts_Hem','DD_Arm_','DD_Leg_')):
        row['first_vertices']=[list(v.co) for v in list(ob.data.vertices)[:30]]
        row['first_faces']=[list(p.vertices) for p in list(ob.data.polygons)[:15]]
    rows.append(row);ev.to_mesh_clear()
report={'source':str(SOURCE),'source_sha256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),'scene':scene.name,'export_collection':model.name,'objects':rows,'total_triangles_evaluated':sum(r['triangles_evaluated'] for r in rows),'excluded_collections':[c.name for c in bpy.data.collections if c!=model],'blender':bpy.app.version_string}
(BASE/'docs/Male_GameReady_v001_before.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for r in sorted(rows,key=lambda r:r['triangles_evaluated'],reverse=True):
    print(r['name'],r['vertices_base'],r['faces_base'],r['triangles_evaluated'],r['modifiers'],flush=True)
print('EXPORT_TOTAL',report['total_triangles_evaluated'],flush=True)
