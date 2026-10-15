import bpy
import json
import hashlib
from pathlib import Path

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_GameReady_v001')
report=json.loads((BASE/'docs/Male_GameReady_v001_metrics.json').read_text(encoding='utf-8'))
target=BASE/'Blender/DD_RoundAthlete_Male_GameReady_v001.blend'
bpy.ops.wm.open_mainfile(filepath=str(target))
notes=(BASE/'docs/Male_GameReady_v001_report.md').read_text(encoding='utf-8')
txt=bpy.data.texts.get('Male_GameReady_v001_README') or bpy.data.texts.get('DD_RoundAthlete_v003_README') or bpy.data.texts.new('Male_GameReady_v001_README')
txt.name='Male_GameReady_v001_README';txt.clear();txt.write(notes)
root=bpy.data.objects['DD_RoundAthlete_ROOT'];root.select_set(True)
cam=bpy.context.scene.camera
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_rotation=cam.rotation_euler.to_quaternion()
            area.spaces.active.region_3d.view_location=(0,0,1)
            area.spaces.active.region_3d.view_distance=3.8
bpy.ops.wm.save_as_mainfile(filepath=str(target))
bpy.ops.wm.open_mainfile(filepath=str(target))
dep=bpy.context.evaluated_depsgraph_get();total=0
for row in report['objects']:
    ob=bpy.data.objects[row['name']];ev=ob.evaluated_get(dep);me=ev.to_mesh();me.calc_loop_triangles()
    assert len(me.loop_triangles)==row['after_triangles'],row['name']
    total+=len(me.loop_triangles);ev.to_mesh_clear()
assert total==89608
assert hashlib.sha256(Path(report['source']).read_bytes()).hexdigest()==report['source_sha256']
assert sum(o.type=='ARMATURE' for o in bpy.context.scene.objects)==0
assert not [o.name for o in bpy.context.scene.objects if o.animation_data]
print('REOPEN_VERIFIED_EXPORT_TOTAL',total,flush=True)
print('SOURCE_HASH_UNCHANGED',report['source_sha256'],flush=True)
print('FINAL_SCENE',bpy.context.scene.name,flush=True)
print('EXPORT_MESH_COUNT',len(report['objects']),flush=True)
