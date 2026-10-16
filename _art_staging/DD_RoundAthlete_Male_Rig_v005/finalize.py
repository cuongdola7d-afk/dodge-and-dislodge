from pathlib import Path
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v005')
exec(compile((BASE/'measure.py').read_text(),'measure.py','exec'))
import hashlib,numpy as np
chosen=json.loads((BASE/'docs/chosen.json').read_text())
pose(**chosen['params'],log=False)
main=rig.animation_data.action
assert main.name=='DD_Rig_TestPoses_v005_ONLY'

def actiondump(a):
    return [{'path':fc.data_path,'index':fc.array_index,'keys':[[list(k.co),k.interpolation,list(k.handle_left),list(k.handle_right)] for k in fc.keyframe_points]} for l in a.layers for st in l.strips for bag in st.channelbags for fc in bag.fcurves]

for name,rows in source['actions'].items():
    assert actiondump(bpy.data.actions[name])==rows,('Protected action changed',name)
newrows=actiondump(main);oldrows=source['actions'][source['source_action']]
assert len(newrows)==len(oldrows)
for new,old in zip(newrows,oldrows):
    assert (new['path'],new['index'])==(old['path'],old['index'])
    assert [k[:2] for k in new['keys'] if k[0][0]!=25]==[k[:2] for k in old['keys'] if k[0][0]!=25]
for name,digest in source['geometry'].items():
    o=bpy.data.objects[name]
    actual=hashlib.sha256(json.dumps({'v':[list(v.co) for v in o.data.vertices],'f':[list(p.vertices) for p in o.data.polygons]},sort_keys=True).encode()).hexdigest()
    assert actual==digest
    assert {'groups':[g.name for g in o.vertex_groups],'v':[[[g.group,g.weight] for g in v.groups] for v in o.data.vertices]}==source['weights'][name]
for name,rows in source['rest'].items():
    assert max(abs(rig.data.bones[name].matrix_local[i][j]-rows[i][j]) for i in range(4) for j in range(4))<1e-7
assert hashlib.sha256(Path(source['source']).read_bytes()).hexdigest()==source['source_hash']

results={}
for label,f in [('Neutral',1),('Crouch',25),('ThrowReady',49)]:
    scene.frame_set(f);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get()
    points=[];tri=0;maxinf=0;zero=0;bodyerror=0
    for name in source['mesh_objects']:
        o=bpy.data.objects[name];e=o.evaluated_get(dep);me=e.to_mesh();me.calc_loop_triangles()
        ps=[e.matrix_world@v.co for v in me.vertices];points+=ps;tri+=len(me.loop_triangles)
        for v in me.vertices:
            ws=[g.weight for g in v.groups if g.weight>1e-7]
            maxinf=max(maxinf,len(ws));zero+=not ws;assert abs(sum(ws)-1)<1e-6
        if name=='DD_Body_HeadTorso':bodyerror=max((p-skin('Head')@v.co).length for p,v in zip(ps,o.data.vertices))
        e.to_mesh_clear()
    assert tri==89608 and len(rig.data.bones)==20 and zero==0 and maxinf<=4 and bodyerror<1e-6
    m=measure(True)
    m.update({'frame':f,'export_triangles':tri,'max_influences':maxinf,'unassigned':zero,'rigid_egg_error_m':bodyerror,'body_head_extent':m['body_top']-m['body_bottom']})
    m['joints']={s:{'hip':list(rig.pose.bones['Thigh.'+s].head),'knee':list(rig.pose.bones['Shin.'+s].head),'ankle':list(rig.pose.bones['Foot.'+s].head)} for s in ['L','R']}
    m['wrist_bend_degrees']={s:math.degrees((rig.pose.bones['ForeArm.'+s].tail-rig.pose.bones['ForeArm.'+s].head).angle(rig.pose.bones['Hand.'+s].tail-rig.pose.bones['Hand.'+s].head)) for s in ['L','R']}
    if label!='Crouch':
        original=np.load(str(BASE/'docs'/(label+'_before.npy')))
        error=float(np.max(np.linalg.norm(np.array([list(p) for p in points],np.float32)-original,axis=1)))
        assert error==0;m['protected_mesh_position_error_m']=error
        assert max(abs(p.matrix[i][j]-source['poses'][label]['bones'][p.name][i][j]) for p in rig.pose.bones for i in range(4) for j in range(4))<1e-7
    else:
        assert not m['collisions'] and m['cloth_bottom']>=.08 and abs(m['feet_min'])<1e-5
        assert 1.42<m['height']<1.43
    m['bone_length_error_m']=max(abs((p.tail-p.head).length-p.bone.length) for p in rig.pose.bones)
    assert m['bone_length_error_m']<1e-6
    results[label]=m
for frame in range(1,98):
    scene.frame_set(frame);p=rig.pose.bones['Root']
    assert p.location.length<1e-7 and abs(p.rotation_quaternion.w-1)<1e-7 and sum(x*x for x in list(p.rotation_quaternion)[1:])<1e-14
    assert max(abs(x-1) for p in rig.pose.bones for x in p.scale)<1e-5

v003=json.loads((BASE.with_name('DD_RoundAthlete_Male_Rig_v003')/'docs/Male_Rig_v003_metrics.json').read_text())['after']['Crouch']
new=results['Crouch']
report={'source':source['source'],'source_hash':source['source_hash'],'action':main.name,'crouch_frame':25,'parameters':chosen['params'],'v003_reference':v003,'v004_before':source['poses']['Crouch']['height'],'after':results,'protected_actions':list(source['actions']),'protected_actions_unchanged':True,'geometry_weights_rest_unchanged':True,'export_bones':20,'export_triangles':89608,'root_frames_verified':97,'video_regenerated':False,'high_clearance':{'launch_center_m':1.6,'ball_radius_m':.15,'launch_lower_edge_m':1.45,'model_top_m':new['height'],'static_margin_m':1.45-new['height'],'gravity_m_s2':9.81,'scope':'Nominal launch height only. Source HIGH has gravity; this is not a Unity dodge guarantee. No Unity edits or runtime validation.'}}
(BASE/'docs/Male_Rig_v005_metrics.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
readme=f'''# Male Rig v005 — crouch vừa phải

Nguồn giữ nguyên: {source['source']}
SHA-256: {source['source_hash']}
File mới: Blender/DD_RoundAthlete_Male_Rig_v005.blend
Action: {main.name}. Crouch đích là frame **25**, không phải frame chuyển tiếp.

Chỉ chỉnh pose crouch trên bản sao Action. Giữ nguyên mọi Action nguồn, ThrowReady frame 49 và DD_Test_NeutralToThrowReady_v002 (toàn bộ key/handle/interpolation). Neutral và ThrowReady có tọa độ mesh sau modifier và matrix xương trùng nguồn, sai số **0 m**. Step vẫn chỉ là pose kiểm tra. Chưa làm lại video/chuyển tiếp crouch.

So với crouch v003: hạ Hips thêm 5,5 cm, tăng nghiêng về trước từ 10° lên 25°, xoay từ Hips/Spine để thân liền đầu vẫn là một khối trơn. Hai mắt cá cách nhau 0,70 m, mũi chân mở 16°, gối gập {new['knee_flex']['L']:.1f}°. Bàn tay đặt trước hông, cổ tay không bị bẻ xuống. Không sửa rest pose, weight, model, màu, hierarchy hoặc kích thước. Root giữ vị trí/hướng/scale 1 trên toàn bộ 97 frame kiểm tra; chiều dài xương giữ nguyên.

| Chiều cao từ sàn (m) | v003 | v005 |
| --- | ---: | ---: |
| Hips control | {v003['hips_control_z']:.6f} | {new['hips_z']:.6f} |
| Khớp hông/đầu đùi | {v003['hip_socket_z']['L']:.6f} | {new['hip_socket_z']:.6f} |
| Đỉnh thân/đầu | {v003['body_head_top']:.6f} | {new['body_top']:.6f} |
| Chiều cao riêng khối thân/đầu | {v003['body_head_extent']:.6f} | {new['body_head_extent']:.6f} |
| Toàn model gồm phụ kiện | {v003['full_height']:.6f} | {new['height']:.6f} |

v005 cao hơn bản crouch quá sâu v004 khoảng {(new['height']-source['poses']['Crouch']['height'])*100:.1f} cm. Gấu/đáy quần cách sàn {new['cloth_bottom']*100:.1f} cm; đế chân Z≈0. Thân không squash hoặc đổi scale. Chân không bị kéo dài.

Kiểm tra mặt giao: chân–thân/quần/gấu, chân–chân, bàn chân–quần, bàn tay/ngón cái–thân/quần không phát hiện giao ở pose đích. Phần trên đùi vẫn bị thân/quần kiểu nhân vật này che một phần; kiểm tra tĩnh chưa bảo đảm biến dạng ở các khung chuyển tiếp. Không thêm hình học để ép pose.

Vẫn **27 mesh export, 20 xương export, 89.608 tam giác sau modifier**, tối đa **2 ảnh hưởng/vertex**, không có vertex thiếu weight. Không thêm controller, collider, ragdoll hoặc rig mới.

## Khoảng hở với bóng HIGH

Đọc source Unity (không sửa): Dodge&Dislodge/Assets/M4c/BallSettings.asset: Diameter=0.3, HighHeight=1.6, Gravity=9.81. Ở cao độ phóng, mép dưới bóng là **1,45 m**; model v005 cao **{new['height']:.6f} m**, khoảng hở tĩnh **{(1.45-new['height'])*100:.2f} cm**, giả định import cùng tỉ lệ 1 unit=1 m và cùng mặt sàn.

M0dBallRules.cs dòng 48–50 đặt gravity và cao độ phóng; dòng 140 vẫn áp dụng gravity khi bóng chưa grounded. Vì vậy bóng HIGH rơi thấp dần, không giữ một làn cố định 1,6 m. Pose này nằm dưới bóng ở cao độ phóng, **chưa thể khẳng định né được HIGH ở mọi khoảng cách**. Chỉ kiểm tra trong Blender; chưa kiểm tra prefab/scale/hitbox, animation hoặc gameplay Unity. Collider crouch hiện có trong MovementSettings là 0,8 m; không tự ép model về con số đó và không sửa collider.

Previews: ba góc Crouch_After_Front/Side/ThreeQuarter và ba góc Crouch_Before_v003 tương ứng dùng cùng camera, ánh sáng, mặt sàn; Verify_Neutral và Verify_ThrowReady dùng kiểm tra giữ nguyên. File mở ở frame 25.
'''
(BASE/'docs/Male_Rig_v005_crouch_report.md').write_text(readme,encoding='utf-8')
manifest=json.loads(bpy.data.texts['DD_EXPORT_MANIFEST'].as_string())
manifest['export_actions']=[main.name,'DD_Test_NeutralToThrowReady_v002']
manifest['static_crouch_frame']=25
manifest['excluded_action_note']='Old crouch actions are unchanged references; no v005 transition baked.'
(BASE/'docs/Male_Rig_v005_export_manifest.json').write_text(json.dumps(manifest,indent=2))
for name,body in [('DD_RIG_README',readme),('DD_RIG_METRICS',json.dumps(report,indent=2)),('DD_EXPORT_MANIFEST',json.dumps(manifest,indent=2))]:
    t=bpy.data.texts.get(name) or bpy.data.texts.new(name);t.clear();t.write(body)
rig['revision']='Male_Rig_v005';rig['crouch_height_m']=new['height'];rig['test_action']=main.name
rig['remaining_review']='Moderate static crouch. HIGH launch clearance only; source has gravity. No new transition or Unity test. ThrowReady unchanged.'
bpy.data.objects['DD_RoundAthlete_ROOT']['revision']='Male_Rig_v005'
rig.animation_data.action=bpy.data.actions['DD_Rig_TestPoses_v003_ONLY'];render('Before_v003',1024)
rig.animation_data.action=main;render('After',1024)
for label,f in [('Neutral',1),('ThrowReady',49)]:
    scene.frame_set(f);scene.camera.location=(-3.5,-6,2.2)
    scene.camera.rotation_euler=(Vector((0,0,1.0))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.camera.data.ortho_scale=2.6;scene.render.filepath=str(BASE/'Previews'/('Male_Rig_v005_Verify_'+label+'.png'))
    bpy.ops.render.render(write_still=True)
scene.frame_set(25);scene.name='DD_RoundAthlete_Male_Rig_v005'
scene.camera.location=(-3.5,-6,1.9);scene.camera.rotation_euler=(Vector((0,0,.8))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.ortho_scale=2.2;scene.render.filepath='//../Previews/Male_Rig_v005_Crouch_After_ThreeQuarter.png'
for ob in scene.objects:ob.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/'Blender/DD_RoundAthlete_Male_Rig_v005.blend'))
print('FINAL',json.dumps(new),'PROTECTED_ACTIONS_UNCHANGED',len(source['actions']))
