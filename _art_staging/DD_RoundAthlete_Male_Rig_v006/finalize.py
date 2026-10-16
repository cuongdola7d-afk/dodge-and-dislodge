from pathlib import Path
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v006')
exec(compile((BASE/'audit.py').read_text(encoding='utf-8'),'audit.py','exec'))
scene.frame_set(25);bpy.context.view_layer.update()
neutral_head=Matrix(source['poses']['Neutral']['bones']['Head']).to_quaternion()
assert rig.pose.bones['Head'].matrix.to_quaternion().rotation_difference(neutral_head).angle<1e-6
new=results['Crouch']
before=json.loads((BASE.with_name('DD_RoundAthlete_Male_Rig_v005')/'docs/Male_Rig_v005_metrics.json').read_text(encoding='utf-8'))['after']['Crouch']
report={'source':source['source'],'source_hash':source['source_hash'],'action':main.name,'crouch_frame':25,'parameters':chosen['params'],'before_v005':before,'after':results,'protected_actions':list(source['actions']),'protected_actions_unchanged':True,'geometry_weights_rest_unchanged':True,'upright_head_matches_neutral_rotation':True,'export_bones':20,'export_triangles':89608,'root_frames_verified':97,'video_regenerated':False,'high_launch_height_check':{'ball_center_m':1.6,'radius_m':.15,'lower_edge_m':1.45,'body_head_clearance_m':1.45-new['body_top'],'full_model_clearance_m':1.45-new['height'],'status':'Body/head clears nominal launch lower edge, but hair does not. HIGH also has gravity in source. No Unity gameplay validation.'},'limits':'Deeper upright tests caused near-ground shorts or shorts/leg/foot intersections. No squash, scale, rest or weight edits.'}
(BASE/'docs/Male_Rig_v006_metrics.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
readme=f'''# Male Rig v006 — crouch thẳng thân

File mới: Blender/DD_RoundAthlete_Male_Rig_v006.blend
Nguồn giữ nguyên: {source['source']}
SHA-256 nguồn: {source['source_hash']}
Action: {main.name}. Crouch đích tại frame **25**.

Chỉ sửa crouch trên bản sao Action: bỏ góc nghiêng trước 25° của v005, giữ Hips/Spine/Head thẳng như Neutral (0° thêm so với rest); hạ Hips từ Z=0,265 m về 0,190 m. Chỉnh khớp hông và chân để đỡ thân, gối mở; mắt cá cách nhau 0,70 m, bàn chân mở 16° và chạm sàn. Gối gập {new['knee_flex']['L']:.1f}°. Hai tay đặt phía trước hông; điều chỉnh đích cổ tay cho phù hợp thân thẳng, không kéo dài cánh tay.

| Cao độ/chiều cao (m) | v005 | v006 |
| --- | ---: | ---: |
| Hips control | {before['hips_z']:.6f} | {new['hips_z']:.6f} |
| Khớp hông/đầu đùi | {before['hip_socket_z']:.6f} | {new['hip_socket_z']:.6f} |
| Đỉnh thân/đầu từ sàn | {before['body_top']:.6f} | {new['body_top']:.6f} |
| Chiều cao riêng khối thân/đầu | {before['body_head_extent']:.6f} | {new['body_head_extent']:.6f} |
| Toàn nhân vật gồm tóc | {before['height']:.6f} | {new['height']:.6f} |

Toàn nhân vật v006 cao 1,55 m, vẫn thấp hơn crouch v003 (1,633571 m) khoảng 8,4 cm. Đỉnh thân/đầu ở 1,428641 m, tóc ở 1,55 m. Đáy/gấu quần cách sàn {new['cloth_bottom']*100:.2f} cm. Không scale root/xương, squash thân, sửa mesh hoặc rest pose để ép chiều cao. Đã thử hạ thêm: ở 1,50 m toàn model, quần chỉ cách sàn khoảng 8,5 mm; hạ sâu hơn phát sinh xuyên sàn và chân/bàn chân–quần. Giữ mức 1,55 m để dáng và khoảng hở hợp lý. Đùi trên vẫn bị khối thân/quần che một phần do tỉ lệ đã duyệt.

Kiểm tra tại pose đích không phát hiện giao mặt ở các cặp chân–thân/quần/gấu, chân–chân, bàn chân–quần, bàn tay/ngón cái–thân/quần. Gốc tay chôn tại điểm nối như nguồn. Chưa kiểm tra lại các khung chuyển tiếp, chưa dựng video mới.

Giữ nguyên hình học, vật liệu/màu, weights, rest pose và hierarchy. Root đứng yên, scale 1 trên 97 frame kiểm tra. Vẫn **27 mesh, 20 xương export, 89.608 tam giác sau modifier**, tối đa **2 ảnh hưởng/vertex**, không vertex thiếu weight. Chiều dài mọi đoạn xương giữ nguyên.

Neutral frame 1 và ThrowReady frame 49 có mesh sau modifier/matrix xương trùng nguồn, sai số **0 m**. Toàn bộ Action nguồn và clip DD_Test_NeutralToThrowReady_v002 giữ nguyên keyframe, interpolation và handle. Step vẫn chỉ là pose kiểm tra. Không sửa Unity, collider, ragdoll hoặc launch point.

## Kiểm tra với HIGH

Theo source đã đọc: tâm bóng HIGH lúc phóng 1,6 m, bán kính 0,15 m, mép dưới 1,45 m. Thân/đầu v006 thấp hơn mép dưới khoảng {(1.45-new['body_top'])*100:.2f} cm; tóc cao hơn mép dưới khoảng {(new['height']-1.45)*100:.1f} cm. **Toàn silhouette chưa nằm dưới bóng HIGH ở cao độ phóng.** Không tự thay kiểu tóc hoặc squash model để đạt con số. M0dBallRules còn áp dụng Gravity=9.81 lên HIGH, nên quỹ đạo giảm độ cao. Chưa thể xác nhận né HIGH về mặt gameplay; cần kiểm tra prefab/scale/hitbox trong Unity. Model Blender chưa được kiểm thử Unity.

Previews gồm After_Front/Side/ThreeQuarter và Before_v005_Front/Side/ThreeQuarter dùng cùng camera, đèn và sàn. Verify_Neutral/ThrowReady ghi lại tư thế được bảo toàn. File mở ở frame 25. Không coi Action này là clip gameplay hoàn chỉnh.
'''
(BASE/'docs/Male_Rig_v006_crouch_report.md').write_text(readme,encoding='utf-8')
manifest=json.loads(bpy.data.texts['DD_EXPORT_MANIFEST'].as_string())
manifest['export_actions']=[main.name,'DD_Test_NeutralToThrowReady_v002'];manifest['static_crouch_frame']=25
manifest['excluded_action_note']='Archived crouch actions unchanged; no v006 transition baked.'
(BASE/'docs/Male_Rig_v006_export_manifest.json').write_text(json.dumps(manifest,indent=2))
for name,body in [('DD_RIG_README',readme),('DD_RIG_METRICS',json.dumps(report,indent=2)),('DD_EXPORT_MANIFEST',json.dumps(manifest,indent=2))]:
    t=bpy.data.texts.get(name) or bpy.data.texts.new(name);t.clear();t.write(body)
rig['revision']='Male_Rig_v006';rig['crouch_height_m']=new['height'];rig['test_action']=main.name
rig['remaining_review']='Upright static crouch; hair does not clear nominal HIGH lower edge. No transition or Unity test. ThrowReady unchanged.'
bpy.data.objects['DD_RoundAthlete_ROOT']['revision']='Male_Rig_v006'
rig.animation_data.action=bpy.data.actions[source['source_action']];render('Before_v005',1024)
rig.animation_data.action=main;render('After',1024)
for label,f in [('Neutral',1),('ThrowReady',49)]:
    scene.frame_set(f);scene.camera.location=(-3.5,-6,2.2)
    scene.camera.rotation_euler=(Vector((0,0,1.0))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.camera.data.ortho_scale=2.6;scene.render.filepath=str(BASE/'Previews'/('Male_Rig_v006_Verify_'+label+'.png'))
    bpy.ops.render.render(write_still=True)
scene.frame_set(25);scene.name='DD_RoundAthlete_Male_Rig_v006'
scene.camera.location=(-3.5,-6,1.9);scene.camera.rotation_euler=(Vector((0,0,.8))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.ortho_scale=2.2;scene.render.filepath='//../Previews/Male_Rig_v006_Crouch_After_ThreeQuarter.png'
for ob in scene.objects:ob.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_Rig_v006.blend'))
print('UPRIGHT_FINAL',new['height'],'PROTECTED_ACTIONS',len(source['actions']))
