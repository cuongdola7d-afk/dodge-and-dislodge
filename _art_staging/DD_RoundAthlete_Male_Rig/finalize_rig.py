import bpy, json, hashlib
from pathlib import Path
from mathutils import Matrix

BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig')
target=json.loads((BASE/'docs/target.json').read_text())
PREFIX=target['prefix']; filename=target['filename']
path=BASE/'docs'/f'{PREFIX}_metrics.json'
report=json.loads(path.read_text(encoding='utf-8'))
audit=json.loads((BASE/'docs/rig_source_audit.json').read_text(encoding='utf-8'))
scene=bpy.context.scene; rig=bpy.data.objects['DD_Armature']
assert hashlib.sha256(Path(report['source']).read_bytes()).hexdigest()==report['source_hash']
scene.frame_set(1); bpy.context.view_layer.update()
dep=bpy.context.evaluated_depsgraph_get()
detail_names=[r['object'] for r in report['weight_audit'] if r['object'].startswith(('DD_Face_','DD_Hair_','DD_Headband_'))]
rest={}
for name in detail_names:
    ob=bpy.data.objects[name]; ev=ob.evaluated_get(dep); me=ev.to_mesh()
    rest[name]=[ev.matrix_world@v.co for v in me.vertices]; ev.to_mesh_clear()
for label,pose in report['poses'].items():
    scene.frame_set(pose['frame']); bpy.context.view_layer.update(); dep=bpy.context.evaluated_depsgraph_get()
    pb=rig.pose.bones['Head']; skin=rig.matrix_world@pb.matrix@pb.bone.matrix_local.inverted()@rig.matrix_world.inverted()
    error=0; maximum=0; unassigned=0
    for row in report['weight_audit']:
        ob=bpy.data.objects[row['object']]; ev=ob.evaluated_get(dep); me=ev.to_mesh()
        deform={g.index for g in ob.vertex_groups if g.name in rig.data.bones and rig.data.bones[g.name].use_deform}
        for v in me.vertices:
            weights=[g.weight for g in v.groups if g.group in deform and g.weight>1e-7]
            maximum=max(maximum,len(weights)); unassigned+=not weights
        if ob.name in rest:
            error=max(error,max(((ev.matrix_world@v.co)-skin@p).length for v,p in zip(me.vertices,rest[ob.name])))
        ev.to_mesh_clear()
    assert error<1e-5 and maximum<=4 and unassigned==0
    pose['head_details_rigid_error_m']=error
    pose['evaluated_weight_max_influences']=maximum
    pose['evaluated_unassigned_vertices']=unassigned
for frame in range(1,98):
    scene.frame_set(frame); pb=rig.pose.bones['Root']
    assert pb.location.length<1e-7 and abs(pb.rotation_quaternion.w-1)<1e-7
    assert sum(x*x for x in list(pb.rotation_quaternion)[1:])<1e-14
    assert max(abs(rig.matrix_world[i][j]-Matrix.Identity(4)[i][j]) for i in range(4) for j in range(4))<1e-7
scene.frame_set(1); bpy.context.view_layer.update()
for row in audit['objects']:
    ob=bpy.data.objects[row['name']]
    payload={'vertices':[list(v.co) for v in ob.data.vertices],'faces':[list(p.vertices) for p in ob.data.polygons]}
    assert hashlib.sha256(json.dumps(payload,sort_keys=True).encode()).hexdigest()==row['geometry_hash']
    assert [m.name for m in ob.data.materials if m]==row['materials']
    assert [{'name':m.name,'type':m.type} for m in ob.modifiers if m.type!='ARMATURE']==row['modifiers']
    assert max(abs(ob.matrix_world[i][j]-row['matrix'][i][j]) for i in range(4) for j in range(4))<1e-7
report['source_file_unchanged']=True
report['geometry_material_slots_original_modifiers_and_transforms_preserved']=True
report['deformation_notes']=[
    'Small elbow/shoulder creases remain under large bends with standard linear blend skinning; no gameplay motion has been validated.',
    'Shorts leg openings flare in crouch and step. No leg/shorts surface crossing in these held poses. Review the hem silhouette in previews.',
    'Arms intentionally overlap the body at their shoulder roots, including in the source neutral pose. Tested hand/body, hand/shorts, leg/body and leg/shorts pairs have zero surface intersections.',
    'Head details are rigidly bound to Head. Head has no relative rotation to Spine in test poses; independent extreme Head rotation can deform the egg and needs a separate review.'
]
manifest={'armature':'DD_Armature','skeleton_root_bone':'Root','outer_model_root':'DD_RoundAthlete_ROOT','mesh_objects':[r['object'] for r in report['weight_audit']],'export_bones':[b['name'] for b in report['hierarchy']],'excluded_collections':['DD_Preview_Studio'],'exclude_other_scenes':True,'unity_rig_type':'Generic','apply_unit_rescale':False,'action':'DD_Rig_TestPoses_ONLY','action_is_gameplay':False,'export_fbx_created':False}
(BASE/'docs'/f'{PREFIX}_export_manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
path.write_text(json.dumps(report,indent=2),encoding='utf-8')
height=report['poses']['Crouch']['actual_height_m']
readme=f'''# Round Athlete Male Rig v001 — kiểm tra trong Blender

File: {filename}
Nguồn giữ nguyên: DD_RoundAthlete_Male_GameReady_v001.blend
SHA-256 nguồn: {report['source_hash']}

- 27 mesh export, 20 xương export, 0 xương chỉ phục vụ điều khiển. Rig FK trực tiếp; chưa có IK.
- 89.608 tam giác sau toàn bộ modifier, không tính ground/camera/light hoặc scene khác.
- Vertex chưa gán weight: 0; tối đa 4 ảnh hưởng/vertex, chuẩn hóa tổng weight. Kiểm tra cả mesh sau modifier.
- Skinning linear blend, không bật Preserve Volume riêng của Blender.
- Trung tính cao 2,000 m; crouch thử cao {height:.6f} m (khoảng {height:.3f} m). Hai chân chạm sàn, thân không bị ép nhỏ để đạt collider 0,8 m.
- Giữ nguyên dữ liệu hình học, material slots, modifier gốc, transform, màu và kích thước của bản duyệt.
- Mặt, mắt, mũi, tai, tóc và băng đô theo Head. Sai số rigid transform dưới 0,00001 m trong các pose thử.

Hierarchy tái sử dụng cho bản nữ:
```
Root
  Hips
    Spine
      Head
        Clavicle.L/R
          UpperArm.L/R
            ForeArm.L/R
              Hand.L/R
    Hip.L/R
      Thigh.L/R
        Shin.L/R
          Foot.L/R
```
Clavicle theo Head vì vai gắn trên khối thân/đầu liền của nhân vật. Root tại mặt sàn; Root và armature object không dịch chuyển/xoay trong toàn bộ frame 1–97. Quy ước Blender: Z lên, mặt hướng -Y, +X là bên L.

Action DD_Rig_TestPoses_ONLY dùng key Constant, giữ các pose để kiểm tra: neutral frame 1; crouch 25; chuẩn bị ném 49; bước chân 73; về neutral 97. Đây chưa phải animation gameplay và không có root motion. File mở ở frame 1.

Các phần cần duyệt:

- Khớp vai/khuỷu có nếp gấp nhẹ khi gập nhiều; vẫn dùng linear blend phù hợp kiểm tra export Generic.
- Gấu quần mở và hơi loe khi crouch/bước chân; xem ảnh Crouch_Front và Crouch_Side. Trong các pose thử không phát hiện giao mặt chân–quần, chân–thân, tay–thân hoặc tay–quần tại bàn tay. Gốc cánh tay chôn vào thân như nguồn, đây là điểm nối có chủ ý.
- Thân giữ dáng quả trứng trong cả bốn pose (sai số so với rigid transform dưới 0,00001 m). Head chưa xoay độc lập với Spine trong action thử; cần kiểm tra bổ sung nếu animation sau này yêu cầu xoay đầu mạnh.

Ảnh Previews/{PREFIX}_Neutral.png, _Crouch.png, _ThrowReady.png, _Step.png; bổ sung _Crouch_Front.png và _Crouch_Side.png. Cùng camera 3/4, ánh sáng và tỉ lệ ảnh cho bốn pose chính.

Chỉ kiểm tra trong Blender 5.2.2 LTS, chưa kiểm tra Unity. Chưa xuất FBX, chưa làm ragdoll, chưa đổi collider hoặc project Unity. Manifest liệt kê chính xác armature/mesh export và loại studio khỏi export.
'''
(BASE/'docs'/f'{PREFIX}_rig_report.md').write_text(readme,encoding='utf-8')
for name,content in [('DD_RIG_README',readme),('DD_RIG_METRICS',json.dumps(report,indent=2)),('DD_EXPORT_MANIFEST',json.dumps(manifest,indent=2))]:
    t=bpy.data.texts.get(name) or bpy.data.texts.new(name);t.clear();t.write(content)
scene.render.filepath='//../Previews/'+PREFIX+'_Neutral.png'
rig['crouch_height_m']=height
rig['remaining_review']='Minor joint creases and shorts flare; independent Head rotation not tested. Blender only, Unity not tested.'
for ob in scene.objects:ob.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender'/filename))
print('FINALIZED',filename,'CROUCH',height,'source unchanged; head details and evaluated weights verified')
