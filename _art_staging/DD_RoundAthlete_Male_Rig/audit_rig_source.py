import bpy,json,hashlib
from pathlib import Path
from mathutils import Vector
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig')
for d in ['Blender','Previews','docs']:(BASE/d).mkdir(parents=True,exist_ok=True)
SOURCE=Path('F:/Dodge&Dislodge/DodgeDislodge_Art/Blender/DD_RoundAthlete_Male_GameReady_v001.blend')
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
dep=bpy.context.evaluated_depsgraph_get();rows=[];points=[]
for ob in bpy.data.collections['DD_RoundAthlete_Model'].all_objects:
    if ob.type!='MESH':continue
    ev=ob.evaluated_get(dep);me=ev.to_mesh();me.calc_loop_triangles();pts=[ev.matrix_world@v.co for v in me.vertices];points.extend(pts)
    lo=[min(p[i] for p in pts) for i in range(3)];hi=[max(p[i] for p in pts) for i in range(3)]
    payload={'vertices':[list(v.co) for v in ob.data.vertices],'faces':[list(p.vertices) for p in ob.data.polygons]}
    row={'name':ob.name,'parent':ob.parent.name if ob.parent else None,'matrix':[list(r) for r in ob.matrix_world],'vertices':len(ob.data.vertices),'triangles':len(me.loop_triangles),'bounds_min':lo,'bounds_max':hi,'modifiers':[{'name':m.name,'type':m.type} for m in ob.modifiers],'materials':[m.name for m in ob.data.materials if m],'geometry_hash':hashlib.sha256(json.dumps(payload,sort_keys=True).encode()).hexdigest()}
    if ob.name.startswith(('DD_Arm_','DD_Leg_')):
        bins=[]
        for i in range(9):
            z=lo[2]+(hi[2]-lo[2])*i/8
            close=[p for p in pts if abs(p.z-z)<.02]
            if close:bins.append({'z':z,'mean':list(sum(close,Vector())/len(close))})
        row['center_samples']=bins
    rows.append(row);ev.to_mesh_clear()
report={'source':str(SOURCE),'source_hash':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),'scene':bpy.context.scene.name,'mesh_count':len(rows),'triangles':sum(r['triangles'] for r in rows),'bounds_min':[min(p[i] for p in points) for i in range(3)],'bounds_max':[max(p[i] for p in points) for i in range(3)],'objects':rows}
(BASE/'docs/rig_source_audit.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('SOURCE_AUDIT',report['scene'],report['mesh_count'],report['triangles'],report['bounds_min'],report['bounds_max'],flush=True)
for row in rows:
    print(row['name'],row['parent'],row['bounds_min'],row['bounds_max'],row['modifiers'],flush=True)
