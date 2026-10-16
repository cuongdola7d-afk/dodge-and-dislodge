exec(compile((__import__('pathlib').Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v003')/'crouch_static.py').read_text(encoding='utf-8'),'crouch_static.py','exec'))
report=json.loads((BASE/'docs/Male_Rig_v003_metrics.json').read_text(encoding='utf-8'))
before=report['before']['Crouch'];after=report['after']['Crouch']
readme=f'''# Male Rig v003 — Crouch tĩnh

Nguồn giữ nguyên: {report['source']}
SHA-256 nguồn: {report['source_hash']}
File kết quả: Blender/DD_RoundAthlete_Male_Rig_v003.blend

Frame đích: **25** trong Action chính, là pose giữ tĩnh (Constant), không phải một frame đang chuyển tiếp. Đã render trước khi sửa ở Front / Side / ThreeQuarter. Góc 3/4 nhìn từ bên phải nhân vật, gần hướng ảnh Preferences/crouch-target.png.

Action mới **DD_Rig_TestPoses_v003_ONLY** là bản sao để chỉ thay pose Crouch. Các giá trị keyframe ngoài frame 25 giữ nguyên. Toàn bộ Action cũ **DD_Rig_TestPoses_v002_ONLY**, clip **DD_Test_NeutralToThrowReady_v002**, Action bóng và các Action khác đều giữ nguyên dữ liệu keyframe/interpolation/handle. ThrowReady vẫn ở frame 49; Neutral 1; Step 73.

Chẩn đoán trước sửa:

- Gối và cổ chân gần trùng tọa độ trước–sau: gối y≈0,037 m và cổ chân y≈0,040 m. Vì vậy từ Side cẳng chân giống thanh chống, dù chính diện có mở chân.
- Khớp đùi/hông còn ở z≈0,379 m; thân và quần ở trên cao. Thigh có chiều dài khoảng 0,277 m, một phần nằm trong quần.
- Quần dùng Head + Thigh cùng bên (tối đa 20% Thigh ở gấu); kết hợp với hướng gập cũ tạo đáy nhọn và che đùi. Không phát hiện vertex thiếu weight. Đây là tương tác pose/weight, không phải cần thêm độ dày lưới.

Chỉnh **pose**, không sửa rest pose hoặc rig dùng chung:

- Hạ Hips thêm 0,100 m so với Crouch v002 (tổng hạ 0,320 m so với đứng).
- Xoay mỗi xương Hip.L/R xuống 10° trong pose để hạ ổ khớp đùi vào tư thế thu hông; không tịnh tiến tách khớp, không kéo dài xương.
- Hai mắt cá cách nhau 0,700 m, bàn chân hướng ra ngoài 16°, đế tiếp xúc sàn.
- Gối x≈±0,430 m / y≈-0,102 m / z≈0,193 m; mắt cá x≈±0,350 m / y≈0,130 m / z≈0,042 m. Gối ở ngoài và phía trước cổ chân; đường gập đọc được ở cả Front và Side. Gối gập khoảng 121,8° (0° là chân thẳng).
- Khối thân/đầu nghiêng trước 10°, giữ nguyên khối trứng bằng rigid transform, mặt giữ hướng aim yaw.
- Vai thả, tay ở trước hông. Cổ tay chỉ lệch hướng cẳng tay khoảng 6,3° bên L và 4,1° bên R.

**Weight không đổi trong bản này.** Sau chỉnh hông và hướng gập, đáy quần bớt kéo thành khối nhọn ở giữa. Giữ weight hiện tại giúp Neutral và ThrowReady giống tuyệt đối bản duyệt. Không thêm corrective shape, modifier hoặc xương quần.

Chiều cao Crouch trước/sau, đo theo Z từ mặt sàn (m):

| Bộ phận | v002 trước | v003 sau |
| --- | ---: | ---: |
| Hips control (đầu xương Hips) | {before['hips_control_z']:.6f} | {after['hips_control_z']:.6f} |
| Ổ khớp đùi/hông (đầu Thigh.L/R) | {before['hip_socket_z']['L']:.6f} | {after['hip_socket_z']['L']:.6f} |
| Đỉnh thân/đầu từ sàn | {before['body_head_top']:.6f} | {after['body_head_top']:.6f} |
| Độ cao riêng khối thân/đầu theo Z | {before['body_head_extent']:.6f} | {after['body_head_extent']:.6f} |
| Toàn nhân vật gồm tóc | {before['full_height']:.6f} | {after['full_height']:.6f} |

Độ cao theo Z của khối thân thay đổi do góc nghiêng khác; mesh không bị scale/squash. Root giữ vị trí, xoay và scale 1 trên toàn 97 frame. Chiều dài mọi xương giữ nguyên, sai số dưới 0,000001 m.

Kiểm tra bảo toàn:

- Neutral và ThrowReady: toàn bộ tọa độ mesh sau modifier và matrix xương khớp bản nguồn, **sai số 0 m**. Đã lưu thêm ảnh Verify_Neutral và Verify_ThrowReady để xem.
- Rest pose, dữ liệu geometry và weight khớp nguồn; không thay màu hoặc vật liệu.
- Crouch: không phát hiện giao mặt chân–thân/quần/gấu hoặc bàn tay/ngón cái–thân/quần. Gốc cánh tay vẫn là điểm nối chôn nhẹ như nguồn. Sai số đế chân với sàn dưới 0,000001 m.
- 27 mesh export, **20 xương export / 89.608 tam giác sau modifier**, không đổi. Tối đa **2 ảnh hưởng/vertex**, vertex thiếu weight **0**.

Giới hạn và đề xuất nhỏ để duyệt trước khi làm thêm:

- Quần hiện khá sâu và đùi ngắn, nên phần đùi sát hông vẫn khuất. Nếu cần lộ đùi sát ảnh mục tiêu hơn nữa, đề xuất một corrective chỉ cho Crouch nâng nhẹ đáy/mép ống quần khoảng 1–2 cm; kiểm tra lại tiếp giáp và silhouette trước khi dùng. Chưa áp dụng vì có thể đổi thiết kế quần đã duyệt hoặc phát sinh yêu cầu export corrective.
- Thân/đầu liền vẫn giữ trơn và cứng; không ép chiều cao bằng scale, kéo dài chân hoặc đổi collider.
- Chưa đánh giá animation chuyển tiếp cho Crouch v003. Clip/video Crouch v002 vẫn là dữ liệu cũ, không đại diện cho pose mới và loại khỏi danh sách export hiện tại. Không tạo lại video.
- Chỉ kiểm tra trong Blender; chưa kiểm tra hoặc sửa Unity.

Previews: Male_Rig_v003_Crouch_Before_Front/Side/ThreeQuarter.png và After_Front/Side/ThreeQuarter.png, cùng camera/ánh sáng theo từng góc; thêm Verify_Neutral.png và Verify_ThrowReady.png. File mở ở Crouch, frame 25 để duyệt.
'''
(BASE/'docs/Male_Rig_v003_crouch_report.md').write_text(readme,encoding='utf-8')
manifest=json.loads(bpy.data.texts['DD_EXPORT_MANIFEST'].as_string())
manifest['export_actions']=['DD_Rig_TestPoses_v003_ONLY','DD_Test_NeutralToThrowReady_v002']
manifest['excluded_action_note']='DD_Test_NeutralToCrouch_v002 is an unchanged old transition and does not represent the new static Crouch. No new Crouch transition baked.'
manifest['static_crouch_frame']=25
(BASE/'docs/Male_Rig_v003_export_manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
for name,body in [('DD_RIG_README',readme),('DD_RIG_METRICS',json.dumps(report,indent=2)),('DD_EXPORT_MANIFEST',json.dumps(manifest,indent=2))]:
    t=bpy.data.texts.get(name) or bpy.data.texts.new(name);t.clear();t.write(body)
rig['revision']='Male_Rig_v003';rig['crouch_height_m']=after['full_height'];rig['test_action']='DD_Rig_TestPoses_v003_ONLY'
rig['remaining_review']='Static Crouch only; upper thighs partly covered by existing shorts. No Crouch v003 transition tested. ThrowReady unchanged.'
bpy.data.objects['DD_RoundAthlete_ROOT']['revision']='Male_Rig_v003'
main=bpy.data.actions['DD_Rig_TestPoses_v003_ONLY'];rig.animation_data.action=bpy.data.actions['DD_Rig_TestPoses_v002_ONLY'];render('Before',1024)
rig.animation_data.action=main;render('After',1024)
scene.frame_set(25);scene.name='DD_RoundAthlete_Male_Rig_v003';scene.render.filepath='//../Previews/Male_Rig_v003_Crouch_After_ThreeQuarter.png'
for ob in scene.objects:ob.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_Rig_v003.blend'))
print('STATIC_V003_FINALIZED; no shared rig/weight edits; all source actions protected')
