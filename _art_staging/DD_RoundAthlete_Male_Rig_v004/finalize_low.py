exec(compile((__import__('pathlib').Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v004')/'search_low.py').read_text(encoding='utf-8'),'search_low.py','exec'))
import hashlib, numpy as np
chosen=json.loads((BASE/'docs/chosen.json').read_text());pose(**chosen['params'],log=False)
main=rig.animation_data.action
def actiondump(a):
    return [{'path':fc.data_path,'index':fc.array_index,'keys':[[list(k.co),k.interpolation,list(k.handle_left),list(k.handle_right)] for k in fc.keyframe_points]} for l in a.layers for st in l.strips for bag in st.channelbags for fc in bag.fcurves]
for name,rows in source['actions'].items():assert actiondump(bpy.data.actions[name])==rows,('Protected action changed',name)
for new,old in zip(actiondump(main),source['actions'][source['source_action']]):
    assert new['path']==old['path'] and new['index']==old['index']
    assert [k[:2] for k in new['keys'] if k[0][0]!=25]==[k[:2] for k in old['keys'] if k[0][0]!=25]
for name,digest in source['geometry'].items():
    o=bpy.data.objects[name];actual=hashlib.sha256(json.dumps({'v':[list(v.co) for v in o.data.vertices],'f':[list(p.vertices) for p in o.data.polygons]},sort_keys=True).encode()).hexdigest();assert actual==digest
    assert {'groups':[g.name for g in o.vertex_groups],'v':[[[g.group,g.weight] for g in v.groups] for v in o.data.vertices]}==source['weights'][name]
for name,rows in source['rest'].items():assert max(abs(rig.data.bones[name].matrix_local[i][j]-rows[i][j]) for i in range(4) for j in range(4))<1e-7
assert hashlib.sha256(Path(source['source']).read_bytes()).hexdigest()==source['source_hash']
results={}
for label,f in [('Neutral',1),('Crouch',25),('ThrowReady',49)]:
    scene.frame_set(f);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get();points=[];tri=0;maxinf=0;zero=0;bodyerror=0
    for name in source['mesh_objects']:
        o=bpy.data.objects[name];e=o.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles();ps=[e.matrix_world@v.co for v in me.vertices];points+=ps;tri+=len(me.loop_triangles)
        for v in me.vertices:
            ws=[g.weight for g in v.groups if g.weight>1e-7];maxinf=max(maxinf,len(ws));zero+=not ws;assert abs(sum(ws)-1)<1e-6
        if name=='DD_Body_HeadTorso':bodyerror=max((p-skin('Head')@v.co).length for p,v in zip(ps,o.data.vertices))
        e.to_mesh_clear()
    assert tri==89608 and len(rig.data.bones)==20 and zero==0 and maxinf<=4 and bodyerror<1e-6
    m=measure(True);m.update({'frame':f,'export_triangles':tri,'max_influences':maxinf,'unassigned':zero,'rigid_egg_error_m':bodyerror})
    if label!='Crouch':
        original=np.load(str(BASE/'docs'/(label+'_before.npy')));actual=np.array([list(p) for p in points],np.float32);error=float(np.max(np.linalg.norm(actual-original,axis=1)));assert error==0;m['protected_mesh_position_error_m']=error
        assert max(abs(p.matrix[i][j]-source['poses'][label]['bones'][p.name][i][j]) for p in rig.pose.bones for i in range(4) for j in range(4))<1e-7
    else:assert not m['collisions'] and m['cloth_bottom']>=.003 and abs(m['feet_min'])<1e-5
    m['bone_length_error_m']=max(abs((p.tail-p.head).length-p.bone.length) for p in rig.pose.bones);assert m['bone_length_error_m']<1e-6
    results[label]=m
for frame in range(1,98):
    scene.frame_set(frame);p=rig.pose.bones['Root'];assert p.location.length<1e-7 and abs(p.rotation_quaternion.w-1)<1e-7 and sum(x*x for x in list(p.rotation_quaternion)[1:])<1e-14
    assert max(abs(x-1) for p in rig.pose.bones for x in p.scale)<1e-5
report={'source':source['source'],'source_hash':source['source_hash'],'live_scene_backup':str(BASE/'Blender/LiveScene_before_low_crouch.blend'),'live_was_dirty':source['live_was_dirty'],'action':main.name,'crouch_frame':25,'parameters':chosen['params'],'before':{label:{k:v for k,v in row.items() if k!='bones'} for label,row in source['poses'].items()},'after':results,'protected_actions':list(source['actions']),'protected_actions_unchanged':True,'geometry_weights_rest_unchanged':True,'export_bones':20,'export_triangles':89608,'root_frames_verified':97,'lowest_claim':'Lowest collision-free pose found in the tested upright crouch parameter range; not a proof of a global mathematical minimum.','video_regenerated':False}
ground=bpy.data.objects['DD_Preview_Ground'];zmin=min((ground.matrix_world@Vector(p)).z for p in ground.bound_box);ground.location.z-=zmin
report['preview_ground_adjustment_m']=-zmin
(BASE/'docs/Male_Rig_v004_metrics.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
old=source['poses']['Crouch'];new=results['Crouch']
readme=f'''# Male Rig v004 — Low Crouch tĩnh

Nguồn v003 giữ nguyên: {source['source']}
SHA-256: {source['source_hash']}
Scene hiện tại có trạng thái chưa lưu; đã chụp bản dự phòng LiveScene_before_low_crouch.blend trong thư mục staging trước khi chỉnh. Các thay đổi trong model hiện tại được giữ.

File: Blender/DD_RoundAthlete_Male_Rig_v004.blend
Action: {main.name}, Crouch tĩnh frame **25**. Chỉ đổi pose tại frame 25 trên bản sao Action; mọi Action nguồn, ThrowReady frame 49 và clip ThrowReady v002 giữ nguyên. Không tạo lại video.

Đã thử nhiều tổ hợp độ hạ hông, góc nghiêng, hướng gập hông, vị trí bàn chân và gối. Pose chọn là thấp nhất không giao các cặp mesh kiểm tra trong phạm vi thử; không tuyên bố là cực tiểu toán học cho mọi tư thế bất kỳ. Những mẫu thấp hơn đã chạm sàn hoặc xuyên quần/gấu.

Thông số pose: Hips hạ {chosen['params']['drop']:.3f} m so với đứng; gập từ Hips và giữ Spine/Head cùng góc nghiêng {chosen['params']['lean']}°. Hip.L/R thu thêm 15°, gối gập khoảng {new['knee_flex']['L']:.1f}°. Mắt cá cách nhau 0,700 m, mũi chân xoay ngoài 16°. Hai tay hạ theo thân, tay phải dịch nhẹ ra ngoài để ngón cái không xuyên thân. Root gameplay giữ nguyên vị trí, xoay và scale 1; mọi đoạn xương giữ chiều dài gốc.

| Chiều cao từ sàn (m) | v003 trước | v004 sau |
| --- | ---: | ---: |
| Hips control | {old['hips_z']:.6f} | {new['hips_z']:.6f} |
| Ổ khớp đùi/hông | {old['hip_socket_z']:.6f} | {new['hip_socket_z']:.6f} |
| Đỉnh thân/đầu | {old['body_head_top']:.6f} | {new['body_top']:.6f} |
| Toàn nhân vật gồm tóc | {old['full_height']:.6f} | {new['height']:.6f} |

Toàn nhân vật thấp hơn khoảng {(old['full_height']-new['height'])*100:.1f} cm. Ở góc nghiêng này, đỉnh khối thân gần trùng điểm cao nhất toàn model; tóc không còn là phần cao nhất. Gấu/đáy quần còn cách mặt sàn khoảng {new['cloth_bottom']*1000:.1f} mm. Đế chân ở Z=0 với sai số dưới 0,000001 m. Plane preview được đưa từ Z=-0,004 về Z=0 để thể hiện tiếp xúc đúng; plane này không export.

Không đổi dữ liệu mesh, màu, weight, rest pose hoặc hierarchy. Khối thân/đầu giữ rigid transform; không squash/scale, không kéo dài chân. Vẫn **20 xương export, 89.608 tam giác sau modifier, 27 mesh**, tối đa **2 ảnh hưởng/vertex**, không có vertex thiếu weight.

Kiểm tra bảo toàn: Neutral và ThrowReady có tọa độ mesh sau modifier và matrix xương khớp trạng thái đầu phiên, sai số **0 m**. Toàn bộ Action nguồn giữ nguyên keyframe/interpolation/handle. Root đứng yên trên 97 frame Action mới. Chưa kiểm tra chuyển tiếp Low Crouch hoặc Unity; không đổi collider, launch point hay animation gameplay.

Kiểm tra giao mặt ở Crouch: chân–thân/quần/gấu, chân–chân, bàn chân–quần, bàn tay/ngón cái–thân/quần đều không phát hiện giao. Gốc cánh tay vẫn chôn nhẹ tại điểm nối như nguồn. Đây là crouch rất sâu: phần lớn đùi bị quần che và quần gần sàn; không đánh giá tư thế thăng bằng động/vật lý. Muốn hạ thêm cần xem lại quần và khả năng gập của model, thay vì tiếp tục hạ hông xuyên sàn.

Previews: Male_Rig_v004_Crouch_Before/After_Front/Side/ThreeQuarter.png; bổ sung Verify_Neutral.png và Verify_ThrowReady.png. Ba góc trước/sau dùng cùng camera, ánh sáng và sàn. File mở ở frame 25 để duyệt pose tĩnh.
'''
(BASE/'docs/Male_Rig_v004_crouch_report.md').write_text(readme,encoding='utf-8')
manifest=json.loads(bpy.data.texts['DD_EXPORT_MANIFEST'].as_string());manifest['export_actions']=[main.name,'DD_Test_NeutralToThrowReady_v002'];manifest['static_crouch_frame']=25;manifest['excluded_action_note']='Old Crouch transition actions are unchanged references, not Low Crouch v004. No new transition baked.'
(BASE/'docs/Male_Rig_v004_export_manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
for name,body in [('DD_RIG_README',readme),('DD_RIG_METRICS',json.dumps(report,indent=2)),('DD_EXPORT_MANIFEST',json.dumps(manifest,indent=2))]:
    t=bpy.data.texts.get(name) or bpy.data.texts.new(name);t.clear();t.write(body)
rig['revision']='Male_Rig_v004';rig['crouch_height_m']=new['height'];rig['test_action']=main.name;rig['remaining_review']='Deep static crouch near clothing/ground limit. No transition or Unity test. ThrowReady unchanged.'
bpy.data.objects['DD_RoundAthlete_ROOT']['revision']='Male_Rig_v004'
rig.animation_data.action=bpy.data.actions[source['source_action']];render('Before',1024)
rig.animation_data.action=main;render('After',1024)
for label,f in [('Neutral',1),('ThrowReady',49)]:
    scene.frame_set(f);scene.camera.location=(-3.5,-6,2.2);scene.camera.rotation_euler=(Vector((0,0,1.0))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=2.6;scene.render.filepath=str(BASE/'Previews'/('Male_Rig_v004_Verify_'+label+'.png'));bpy.ops.render.render(write_still=True)
scene.frame_set(25);scene.name='DD_RoundAthlete_Male_Rig_v004';scene.camera.location=(-3.5,-6,1.9);scene.camera.rotation_euler=(Vector((0,0,.70))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=2.0;scene.render.filepath='//../Previews/Male_Rig_v004_Crouch_After_ThreeQuarter.png'
for ob in scene.objects:ob.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_Rig_v004.blend'))
print('LOW_CROUCH_FINALIZED',new['height'],'source actions/meshes protected; no weight edits')
