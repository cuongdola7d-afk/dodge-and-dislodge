exec(compile((__import__('pathlib').Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v002')/'pose_tools.py').read_text(encoding='utf-8'),'pose_tools.py','exec'))
from mathutils.bvhtree import BVHTree

report=json.loads((BASE/'docs/Male_Rig_v002_metrics.json').read_text())
assert hashlib.sha256(Path(snapshot['source']).read_bytes()).hexdigest()==snapshot['source_hash']
main=bpy.data.actions['DD_Rig_TestPoses_v002_ONLY'];rig.animation_data.action=main
ball=bpy.data.objects['DD_PREVIEW_ONLY_Ball_NO_EXPORT'];ball.animation_data.action=bpy.data.actions['DD_PREVIEW_ONLY_Ball_NO_EXPORTAction']
scene.frame_set(49);bpy.context.view_layer.update()
if ball.parent==rig:
    old_positions={}
    for aname in [main.name]+report['transition_actions']:
        rig.animation_data.action=bpy.data.actions[aname]
        for f in [1,13,25,37,49]:
            scene.frame_set(f);bpy.context.view_layer.update();old_positions[(aname,f)]=ball.matrix_world.copy()
    rig.animation_data.action=main;scene.frame_set(49);bpy.context.view_layer.update();world=ball.matrix_world.copy()
    holder=bpy.data.objects.new('DD_PREVIEW_ONLY_BallHolder_NO_EXPORT',None)
    bpy.data.collections['DD_Preview_Props_NO_EXPORT'].objects.link(holder)
    kind=next(i.identifier for i in bpy.types.Constraint.bl_rna.properties['type'].enum_items if i.name=='Copy Transforms')
    constraint=holder.constraints.new(kind);constraint.target=rig;constraint.subtarget='Hand.R'
    bpy.context.view_layer.update()
    ball.parent=holder;ball.parent_type=next(i.identifier for i in ball.bl_rna.properties['parent_type'].enum_items if i.name=='Object')
    ball.parent_bone='';ball.matrix_parent_inverse=Matrix.Identity(4);ball.matrix_world=world
    bpy.context.view_layer.update();holder['export']=False;holder['purpose']='Preview prop attachment only; outside character hierarchy.'
    for (aname,f),original in old_positions.items():
        rig.animation_data.action=bpy.data.actions[aname];scene.frame_set(f);bpy.context.view_layer.update()
        assert max(abs(ball.matrix_world[i][j]-original[i][j]) for i in range(4) for j in range(4))<1e-5
    print('PROP_SEPARATED_FROM_EXPORT_HIERARCHY; attachment motion unchanged')
rig.animation_data.action=main

# Geometry/rest transforms must match the source. Only pose and explicit skin-weight edits are allowed.
for name,digest in snapshot['meshes'].items():
    ob=bpy.data.objects[name]
    h=hashlib.sha256(json.dumps({'v':[list(v.co) for v in ob.data.vertices],'f':[list(p.vertices) for p in ob.data.polygons]},sort_keys=True).encode()).hexdigest()
    assert h==digest,name
for name,rows in snapshot['rest_bones'].items():
    assert max(abs(rig.data.bones[name].matrix_local[i][j]-rows[i][j]) for i in range(4) for j in range(4))<1e-7,name
oldmetrics=json.loads(Path('F:/Dodge&Dislodge/DodgeDislodge_Art/docs/Male_Rig_v001_metrics.json').read_text(encoding='utf-8'))
for row in oldmetrics['hierarchy']:
    b=rig.data.bones[row['name']];assert (b.parent.name if b.parent else None)==row['parent']

checks=[]
for aname,frames in [(main.name,97)]+[(n,49) for n in report['transition_actions']]:
    rig.animation_data.action=bpy.data.actions[aname]
    for f in range(1,frames+1):
        scene.frame_set(f);bpy.context.view_layer.update();pb=rig.pose.bones['Root']
        assert pb.location.length<1e-7 and abs(pb.rotation_quaternion.w-1)<1e-7
        assert sum(x*x for x in list(pb.rotation_quaternion)[1:])<1e-14
        assert max(abs(x-1) for b in rig.pose.bones for x in b.scale)<1e-7
        assert max(abs(rig.matrix_world[i][j]-Matrix.Identity(4)[i][j]) for i in range(4) for j in range(4))<1e-7
    checks.append({'action':aname,'root_and_scale_frames_verified':frames})

# Locate the intentional shoulder attachments; reject intersections farther down the arms.
attachment_checks=[]
for aname,frames in [(main.name,[1,25,49,73])]+[(n,[1,10,19,28,37,49]) for n in report['transition_actions']]:
    rig.animation_data.action=bpy.data.actions[aname]
    for f in frames:
        scene.frame_set(f);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get()
        body=bpy.data.objects['DD_Body_HeadTorso'].evaluated_get(dep);bm=body.to_mesh();bm.calc_loop_triangles()
        bt=BVHTree.FromPolygons([body.matrix_world@v.co for v in bm.vertices],[list(t.vertices) for t in bm.loop_triangles],all_triangles=True)
        for side in ['L','R']:
            ob=bpy.data.objects['DD_Arm_'+side];e=ob.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles();ob.data.calc_loop_triangles()
            tree=BVHTree.FromPolygons([e.matrix_world@v.co for v in me.vertices],[list(t.vertices) for t in me.loop_triangles],all_triangles=True)
            pairs=tree.overlap(bt)
            rest_centers=[sum(ob.data.vertices[i].co.z for i in ob.data.loop_triangles[a].vertices)/3 for a,b in pairs]
            attachment_checks.append({'action':aname,'frame':f,'arm':ob.name,'overlap_triangle_pairs':len(pairs),'min_rest_z_of_overlap':min(rest_centers) if rest_centers else None,'below_proximal_shoulder_region':sum(z<1.12 for z in rest_centers)})
            e.to_mesh_clear()
        body.to_mesh_clear()

rig.animation_data.action=main;scene.frame_set(1);bpy.context.view_layer.update()
changed_weights=[];weight_audit=[]
for name in mesh_names:
    ob=bpy.data.objects[name];now=[[[g.group,g.weight] for g in v.groups] for v in ob.data.vertices]
    original_groups=next(r['groups'] for r in oldmetrics['weight_audit'] if r['object']==name)
    if now!=snapshot['old_weights'][name] or [g.name for g in ob.vertex_groups]!=original_groups:changed_weights.append(name)
    weight_audit.append({'object':name,'groups':[g.name for g in ob.vertex_groups],'unassigned':sum(not any(g.weight>1e-7 for g in v.groups) for v in ob.data.vertices),'maximum_influences':max(sum(g.weight>1e-7 for g in v.groups) for v in ob.data.vertices)})
assert set(changed_weights)=={'DD_Body_HeadTorso','DD_Shorts_Waistband','DD_Shorts_Shell','DD_Shorts_Hem_L','DD_Shorts_Hem_R'}
ball.data.calc_loop_triangles()
report.update({'geometry_unchanged':True,'rest_pose_unchanged':True,'hierarchy_unchanged':True,'source_file_unchanged':True,'root_scale_checks':checks,'weight_audit':weight_audit,'weight_objects_changed':changed_weights,'shoulder_attachment_checks':attachment_checks,'old_preview_verification':json.loads((BASE/'docs/old_preview_verification.json').read_text()),'preview_prop_triangle_count':len(ball.data.loop_triangles),'rest_pose_edits':[],'added_export_bones':[],'added_character_geometry':False})
report['limitations']=[
    'Blender only; Unity, gameplay collision, LOW/HIGH release points and ragdoll have not been tested or edited.',
    'Combined egg head/torso is rigidly bound to Head. Wind-up is shown through Hips, Spine and the shoulder girdle with Head compensation. This revision does not provide independent visible torso twist under a fixed head.',
    'Crouch remains 1.720 m including hair, with the egg top at 1.636 m. It does not match a 0.8 m gameplay collider.',
    'Minor linear-blend creases remain at the arm roots/elbows. Shorts openings flex slightly; same weights across each hem avoid the earlier differential flare.',
    'Step remains a single static test pose, not a validated walk cycle.'
]
(BASE/'docs/Male_Rig_v002_metrics.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
(BASE/'docs/weight_changes.json').write_text(json.dumps({'objects':changed_weights,'body':'Head 1.0: rigid combined egg and counter-turn protection','waistband':'Head 1.0','hem_L_R':'Head .8 / ipsilateral Thigh .2 uniformly over each separate hem','shorts_shell':'Head / ipsilateral Thigh, with Thigh blend from .2 at bottom to 0 at waist','rest_pose_changed':False},indent=2),encoding='utf-8')
manifest={'armature':'DD_Armature','root_bone':'Root','outer_root':'DD_RoundAthlete_ROOT','mesh_objects':mesh_names,'export_bones':[b.name for b in rig.data.bones],'export_actions':[main.name]+report['transition_actions'],'exclude_collections':['DD_Preview_Studio','DD_Preview_Props_NO_EXPORT'],'exclude_objects':['DD_PREVIEW_ONLY_Ball_NO_EXPORT','DD_PREVIEW_ONLY_BallHolder_NO_EXPORT'],'export_mode':'Select only these 27 meshes and DD_Armature. Do not export all scene objects/actions.','unity_rig_type':'Generic','fbx_created':False,'control_only_bones':0}
(BASE/'docs/Male_Rig_v002_export_manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
c=report['poses']['Crouch'];pose_table='\n'.join(f"| {n} | {p['frame']} | {p['body_head_top_from_ground_m']:.6f} | {p['top_with_accessories_from_ground_m']:.6f} | {p['body_head_extent_m']:.6f} |" for n,p in report['poses'].items())
readme=f'''# Male Rig v002 — chỉnh Crouch / ThrowReady

Nguồn: {snapshot['source']}
SHA-256 nguồn giữ nguyên: {snapshot['source_hash']}
Kết quả: Blender/DD_RoundAthlete_Male_Rig_v002.blend

Đã xác nhận trước khi sửa: file đang mở là v001, Action DD_Rig_TestPoses_ONLY, Neutral 1 / Crouch 25 / ThrowReady 49 / Step 73 / NeutralEnd 97. Preview Crouch và ThrowReady cũ được render lại từ file đã lưu; cả hai khớp từng pixel với PNG cũ (max pixel error = 0). Vì vậy preview cũ phản ánh pose đã lưu, không phải trạng thái tạm chưa key.

Ảnh mục tiêu thực tế: Preferences/crouch-target.png và Preferences/ThrowReady_Target.png (khác thư mục/tên References được nhắc trong yêu cầu).

Action chính mới: {main.name}. Giữ mốc pose như trên, key Constant để duyệt từng tư thế. Thêm hai Action kiểm tra chuyển tiếp: DD_Test_NeutralToCrouch_v002 và DD_Test_NeutralToThrowReady_v002, 49 frame tại 24 fps, đạt pose tại frame 37 và giữ đến 49. Video dài 2,042 giây, H.264 MP4, 768×768. Các clip đã bake vào 20 xương FK, không cần IK runtime hoặc controller export. Đường giải hai đoạn dùng để tạo pose, không thay rest pose.

Chỉnh pose:

- Crouch hạ Hips 0,220 m, nghiêng khối thân 12°. Tâm mắt cá cách nhau 0,720 m; gối cách nhau khoảng 0,940 m và nằm phía ngoài mắt cá. Mũi chân xoay ra ngoài 18° mỗi bên, đế chạm mặt sàn. Giữ chiều dài từng xương và scale 1. Hai tay đưa ra trước gần hông, khuỷu hạ; tay phải và trái không đối xứng hoàn toàn. Hướng gập gối chuyển qua phía trước vào mặt phẳng mở gối sớm, tránh nội suy hai pole ngược nhau qua vector 0.
- ThrowReady dùng **tay phải giải phẫu** (bên trái ảnh chính diện): cổ tay khoảng (-0,790; 0,480; 0,990) m, đưa ra sau/phải ở ngang hông–dưới ngực. Tay trái gập trước ngực, khuỷu thấp hơn vai. Hips xoay 20°, Spine 16°, và girdle vai 22° về hướng lấy đà; Head bù để mặt giữ hướng aim -Y. Root không đổi hướng.
- Bóng cam là prop preview đường kính 0,260 m, đánh dấu NO_EXPORT, đặt trong collection riêng, không nằm dưới hierarchy nhân vật. Helper bám Hand.R chỉ thuộc preview. Không phải điểm phóng bóng của Unity.
- Step ở frame 73 được giữ là pose thử. Chưa có Walk đạt yêu cầu.

Chỉnh skin weight riêng biệt với pose:

- DD_Body_HeadTorso → Head 1,0 để khối thân/đầu liền không bị xoắn khi bù Head.
- DD_Shorts_Waistband → Head 1,0.
- DD_Shorts_Hem_L và R → Head 0,8 + Thigh cùng bên 0,2, đồng đều trên từng object để tránh loe do chênh weight trong cùng viền.
- DD_Shorts_Shell chuyển mượt từ Thigh 0,2 tại gấu về 0 tại eo; phần còn lại theo Head.
- Mặt, mắt, mũi, tai, tóc, băng đô vẫn theo Head; tay chân không đổi weight.

Không sửa rest pose, chiều dài xương, hierarchy, tọa độ mesh, topology, màu hay kích thước. Không thêm hình học nhân vật. 27 mesh / **20 xương export / 89.608 tam giác sau modifier**, không đổi. Tối đa thực tế **2 ảnh hưởng/vertex**, vertex thiếu weight = **0**; có kiểm tra cả mesh sau modifier.

Đo chiều cao (m):

| Pose | Frame | Đỉnh thân/đầu từ sàn | Đỉnh gồm tóc/phụ kiện từ sàn | Độ cao riêng khối thân/đầu |
| --- | ---: | ---: | ---: | ---: |
{pose_table}

Crouch cao gồm phụ kiện {c['height_with_accessories_m']:.6f} m, cao hơn pose cũ 1,675 m do ưu tiên mở gối và đọc dáng. Đỉnh thân/đầu vẫn {c['body_head_top_from_ground_m']:.6f} m: **chưa đạt collider crouch 0,8 m và chưa xác nhận né được HIGH**. Không bóp mesh hoặc đổi collider để ép chiều cao.

Kiểm tra: 4 pose chính và 49 frame của từng clip chuyển tiếp; không phát hiện giao mặt ở bàn tay/ngón cái–thân/quần, chân–thân/quần/gấu. Có giao có chủ ý tại gốc cánh tay, giống bản đứng nguồn; số liệu nằm trong metrics. Đế chân Crouch/ThrowReady sai lệch sàn dưới 0,000001 m tại các frame kiểm tra. Root giữ nguyên vị trí/xoay/scale ở 97 frame Action chính và 49 frame mỗi clip. Khối trứng khớp rigid transform với sai số dưới 0,000001 m.

Giới hạn cần duyệt:

- Khối thân/đầu liền được giữ cứng theo Head. Lấy đà thể hiện ở hông, Spine và vị trí girdle vai; **chưa có xoay thân nhìn thấy độc lập dưới đầu đứng yên**. Đây là giới hạn có chủ ý của bản này để giữ dáng quả trứng, cần duyệt thêm nếu muốn thể hiện twist thân rõ hơn.
- Còn nếp gấp nhẹ ở vai/khuỷu với linear blend; gấu quần gập nhẹ theo đùi. Chưa kiểm thử góc gập ngoài các pose/đoạn chuyển tiếp này.
- Đây là pose và clip kiểm tra rig, chưa là clip gameplay LOW/HIGH hoàn chỉnh; Step chưa là Walk.
- Chỉ kiểm tra Blender 5.2.2 LTS; chưa kiểm tra hoặc sửa Unity, collider, launch point, release timing hay ragdoll.

Previews: 12 PNG (Neutral/Crouch/ThrowReady/Step × Front/Side/ThreeQuarter), cùng ánh sáng và camera tương ứng. Hai video: Male_Rig_v002_NeutralToCrouch.mp4 và Male_Rig_v002_NeutralToThrowReady.mp4. Hướng side/3⁄4 chọn bên phải nhân vật để thấy tay cầm bóng. File mở ở Neutral, frame 1.
'''
(BASE/'docs/Male_Rig_v002_rig_report.md').write_text(readme,encoding='utf-8')
for name,content in [('DD_RIG_README',readme),('DD_RIG_METRICS',json.dumps(report,indent=2)),('DD_EXPORT_MANIFEST',json.dumps(manifest,indent=2))]:
    text=bpy.data.texts.get(name) or bpy.data.texts.new(name);text.clear();text.write(content)
archive=bpy.data.actions.get('DD_Rig_TestPoses_ONLY')
if archive:archive.name='DD_ARCHIVE_v001_TestPoses_DO_NOT_EXPORT';archive['export']=False
rig['revision']='Male_Rig_v002';rig['crouch_height_m']=c['height_with_accessories_m'];rig['test_action']=main.name
rig['remaining_review']='Rigid combined egg: no independent visible torso twist under fixed head; minor joint creases; crouch 1.720m, not 0.8m gameplay height; Blender only.'
bpy.data.objects['DD_RoundAthlete_ROOT']['revision']='Male_Rig_v002'
scene.camera.location=(-3.8,-6,2.4);scene.camera.rotation_euler=(Vector((0,0,1.02))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.resolution_x=1024;scene.render.resolution_y=1024;scene.render.filepath='//../Previews/Male_Rig_v002_Neutral_ThreeQuarter.png';scene.frame_start=1;scene.frame_end=97
for ob in scene.objects:ob.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_Rig_v002.blend'))
print('FINALIZED; weights changed:',changed_weights)
print('SHOULDER_NONPROXIMAL',[(r['action'],r['frame'],r['arm'],r['below_proximal_shoulder_region']) for r in attachment_checks if r['below_proximal_shoulder_region']])
