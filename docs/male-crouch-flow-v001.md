# Male crouch flow v001 — 2026-10-17

> **Cập nhật 18/10/2026:** [HIGH hai pha v001](high-flight-v001.md) thay đổi có chủ đích quỹ đạo: HIGH giữ độ cao trong pha attack trước tường đầu tiên, sau đó chịu gravity. Các mô tả “gravity giữ nguyên” và video bóng rơi trước tường dưới đây là kết quả lịch sử ngày 17/10. Damage vẫn theo capsule thực tế, không miễn HIGH khi crouch.

> **Preview v001 có lỗi hiển thị tóc, không dùng clip này để duyệt attachment.** Xem [xác minh Play Mode v003](male-hair-playmode-v003.md) để phân biệt lỗi quay Editor với thao tác Ctrl trực tiếp, bằng chứng live và số đo đã xác nhận lại. Preview v002 trước là quay Editor theo bước, chưa phải kiểm tra input Play Mode. Model, FBX và dữ liệu pose v011 giữ nguyên.
>
> Cập nhật: đã có [bản tích hợp player gameplay thử v001](male-gameplay-integration-v001.md), kiểm tra runtime scripted/loopback; input người dùng và online vẫn chưa kiểm tra. Các ghi chú “chưa gắn rig” dưới đây mô tả thời điểm bàn giao crouch ban đầu.

## Quy tắc đã đính chính

Crouch né bằng hình học capsule. **Không có miễn hit HIGH theo trạng thái Crouched.** HIGH đã rơi thấp, nảy tường hoặc quay lại vẫn gây hit, mất HP và ragdoll nếu tiếp xúc capsule và thỏa các điều kiện gây sát thương hiện có. LOW, gravity, phản xạ bóng, tốc độ gây damage, tiêu thụ damage và ragdoll giữ nguyên.

Nhánh miễn HIGH từng được thử trong lượt làm này đã được gỡ, cùng lịch sử khoảng miễn hit. `M0dBallRules.cs` và `M0dBallState.cs` không có diff so với Git HEAD. Tóc/cosmetic không có collider và không tham gia truy vấn hit.

## Hiện trạng và phần code đã sửa

Trước đây Ctrl đổi `Crouched` và chiều cao capsule ngay trong movement step. Chưa có rig Animator gắn vào player: `BodyVisual` là capsule mesh, được co scale và đặt ở giữa collider.

Giữ mô hình authority hiện có: movement owner ghi `M1MovementSnapshot`; match authority xử lý sweep/hit của bóng dựa trên geometry nhận được. Không thêm RPC, NetworkVariable hoặc cơ chế authority riêng cho crouch.

`M1CrouchState` gồm Standing, EnteringCrouch, Crouched, ExitingCrouch; `Progress` 0–1, held intent, thời lượng đã chụp khi đổi hướng và các mốc phục vụ kiểm tra. Gameplay tăng/giảm progress bằng `MoveTowards`; capsule dùng `Lerp(StandingHeight, CrouchingHeight, Progress)`. Adapter lấy chính progress này để sample pose-space, không tự chạy timer.

- Giữ Ctrl: vào Entering; đạt progress 1: Crouched.
- Nhả sớm: giảm từ progress hiện tại; nhấn lại: tăng từ mức hiện tại. Không reset về đầu clip.
- `CompletedAt` chỉ là mốc hoàn thành pose, **không phải mốc miễn hit**. Nhả Ctrl không tạo luật hit đặc biệt; capsule nở dần, bóng vẫn được kiểm tra theo hình học thực tế.
- Pause giữ nguyên progress, collider, thời lượng, mốc và revision. Snapshot recovery mang đủ dữ liệu để tiếp tục từ mức đang có.
- Giữ các gate hiện có: grounded, không jump/dash; movement không chạy khi match/recovery/body state không cho phép. Jump/dash và mất mặt sàn hủy crouch theo ưu tiên cũ.
- Crouch speed vẫn 2,2 m/s khi intent được chấp nhận; sprint/jump/dash, throw gate và aim không được thiết kế lại.
- Layout snapshot có thay đổi. Các peer cần cùng bản code; chưa xác minh tương thích client cũ.

Thời gian thử 0,15 s cho toàn quãng 0→1 và 1→0, chỉnh tại `M1MovementSettings.EnterCrouchSeconds / ExitCrouchSeconds`. M1 và M4c MovementSettings assets đã có hai trường này. Đảo chiều giữa chừng chỉ đi phần quãng còn lại. Đổi cấu hình giữa một chiều chuyển động không thay thời lượng đã chụp trong snapshot.

Thông số đọc từ source/assets hiện có, không đổi:

| Thông số | Giá trị |
|---|---:|
| Capsule đứng / crouch | 1,8 / 0,8 m |
| Bán kính capsule | 0,35 m |
| Tâm HIGH / LOW | 1,6 / 0,45 m |
| Bán kính bóng | 0,15 m |
| Mép dưới HIGH tại độ cao tham chiếu | 1,45 m |
| Gravity bóng | 9,81 m/s² |

Mép dưới 1,45 m là đường tham chiếu ở độ cao tâm ban đầu. Bóng thực tế rơi theo gravity; không thể dùng đường này để hứa mọi HIGH đều đi qua.

## Blender và FBX

Art root: `F:/Dodge&Dislodge/DodgeDislodge_Art`.

- Nguồn mới nhất đã chuẩn bị export: `Blender/DD_RoundAthlete_Male_Rig_v010_ExportPrep.blend`.
- SHA256 nguồn, kiểm tra trước/sau: `0e4e55616ac7af317bf22f5b8c72049295ec15c02817bf8d76118384b74d3229`.
- Blender đang mở qua MCP là v009_Clean, frame 49, không có unsaved edits tại lúc kiểm tra; scene đó không bị ghi đè.
- Bản mới: `Blender/DD_RoundAthlete_Male_Rig_v011_CrouchFlow.blend`.
- Action mới `DD_Crouch_PoseSpace_v011`, frame 1–25 ở 24 fps: một không gian pose dài 1 s. Unity sample `Progress × clip.length`; thời gian gameplay vẫn do cấu hình 0,15 s quyết định.
- Giữ nguyên các curve của `DD_Walk_InPlace_v009_REVIEW`, `DD_NeutralToThrowReady_v009_RESTORED_v007`, `DD_Rig_TestPoses_v009_ONLY`. Pose crouch cũ tại frame 25 của test action vẫn còn.
- NeutralToThrowReady vẫn chỉ vào tư thế chuẩn bị, không có nhả bóng. Không thay Walk hoặc thêm bộ animation mới.

Thân quả trứng giữ thẳng, không ngả trước, không scale root/thân hoặc rút ngắn đoạn xương. Chân neo ở sàn; gối mở và gập bằng pose FK tính từ chuỗi hai đoạn. Rest pose, số xương và skin weights giữ nguyên.

| Đo trong Blender, mét tính từ mặt sàn | Neutral | Crouch cũ | Crouch thử mới |
|---|---:|---:|---:|
| Hips joint Z | 0,640 | 0,190 | 0,070 |
| Đỉnh thân/đầu, chưa tính tóc | 1,87864 | 1,42864 | 1,30864 |
| Đỉnh toàn nhân vật, tóc gốc | 2,000 | 1,550 | 1,430 |
| Chiều cao khối thân/đầu | 1,05340 | 1,05340 | 1,05340 |

Pose mới hạ thêm 0,12 m so với pose cũ. Chân có min Z xấp xỉ 0. Quần có corrective `CrouchClothTuck` ở phần vải thấp, bắt đầu sau hip drop 0,45 m, đủ ở 0,57 m; nó không kéo thân, đổi weight hoặc thêm geometry. Unity xác nhận blendshape 0 ở neutral, 100 ở full; mép vải thấp nhất tại full khoảng 0,03306 m trên sàn.

Basis của mesh export được lấy trực tiếp từ merged mesh đã duyệt trong v010, sau đó tách tóc và thêm corrective. Một cách dựng Basis ban đầu gây lệch quần khi phát Walk đã bị thay thế trước bản bàn giao. Kiểm tra Unity cuối so tất cả vị trí vertex của mesh cũ/mới theo hai chiều tại 14 mẫu Walk/ThrowReady: sai lệch lớn nhất **0 m** trong kết quả lấy mẫu. Đây không phải chứng nhận mọi thời điểm hoặc mọi kiểu animation sau này.

Exports mới, chọn riêng model và action crouch; không xuất tất cả Actions/NLA:

```
Exports/Male_CrouchFlow_v001/
  DD_Male_Crouch_Model_v011.fbx
  DD_Male@Crouch_PoseSpace_v011.fbx
  Materials/                 # URP/Lit materials, kèm .meta
  material_palette.json
  crouch_blender_audit.json
```

Walk/ThrowReady FBX đã duyệt vẫn ở `Exports/Male_ExportTrial_v001/`; không thay chúng. Không cần texture: palette hiện tại là màu phẳng. FBX .meta và material .meta đi kèm để giữ remap trong Unity.

Generic, root `DD_RoundAthlete_ROOT/DD_Armature/Root`; đơn vị mét, scale 1, Unity Y lên/Z trước. Export dùng yaw 180° cố định trên outer root chỉ trong thao tác FBX để chuẩn hóa hướng, không key vào Root và không lưu thay đổi đó trong Blender. Bake action riêng ở bước 0,125 frame; không leaf bones, không root motion. Import dùng file scale, bake axis conversion, preserve hierarchy, không optimize hierarchy/resample/compress animation; copy Avatar model cho FBX animation, tối đa 4 ảnh hưởng/vertex và bật import blendshapes.

## Tóc thử và khoảng hở

Mohawk, Twin Buns, Curls là khối low-poly đại diện, chưa phải cosmetic hoàn thiện. Chúng chỉ weight vào Head. Số đo khối cao ban đầu trước điều chỉnh nằm trong `crouch_blender_audit.json`; cả ba vượt đường mép dưới HIGH khi dùng cùng crouch này. Các khối chưa hạ được giữ trong collection ẩn `DD_Cosmetic_RAW_HeightStudy_NO_EXPORT`. Có phương án hạ riêng phần nhô tóc về đỉnh neutral 2,0 m, không chỉnh đầu/thân/hitbox, để người dùng duyệt. Không coi tỷ lệ tóc đã điều chỉnh là thiết kế được chốt.

| Khối tóc chưa hạ | Đỉnh neutral | Đỉnh cùng crouch | Vướng mép dưới HIGH |
|---|---:|---:|---:|
| Mohawk | 2,17885 m | 1,60885 m | 0,15885 m |
| Twin Buns | 2,150 m | 1,580 m | 0,130 m |
| Curls | 2,130 m | 1,560 m | 0,110 m |

Tóc hiện tại và ba phương án hạ đều có đỉnh crouch 1,43 m, hở đường HIGH tham chiếu khoảng 0,02 m. Đây là kiểm tra ở đường tham chiếu, không bảo đảm né bóng đã rơi. Không dựng Bowl Cut/Ivy League hoặc bộ nữ trong lượt này.

## Unity, đo lường và kiểm tra

Unity 6000.6.5f1 / URP 17.6.0. Dùng project art hiện có:

`UnityPreview/DD_Male_ExportTrial_v001/Assets/Scenes/DD_Male_CrouchFlow_v001.unity`.

Scene preview cũ và scene/prefab/ProjectSettings/packages của gameplay không bị thay. Project art có bản sao source runtime và fixture cần kiểm tra; đây không phải clone toàn bộ project gameplay.

Scene mới có lưới 0,5 m, camera Side/ThreeQuarter/Front/Gameplay60, capsule wire, bóng và mép dưới HIGH tham chiếu, HUD trạng thái/progress/accepted/full/release/chiều cao/khoảng hở/pause. Play: Ctrl crouch, P pause, H đổi tóc, 1/2/3 đổi camera. Video bóng dùng vị trí tính từ `M0dBallRules.Step` với gravity hiện có; đường vàng chỉ là độ cao tham chiếu. HUD không hiển thị cờ miễn hit.

| Số đo sau import, default hair | Kết quả |
|---|---:|
| Tam giác | 89.608, không đổi |
| Xương export | 20, không đổi |
| Material / submesh active | 9 / 9 |
| SkinnedMeshRenderer active | 2, trước đây 1; tách tóc để đổi proxy |
| SMR trong file gồm tất cả lựa chọn tóc | 5 |
| Tam giác nếu bật nhầm tất cả lựa chọn | 91.960; không phải cấu hình hiển thị |
| Unity vertices mặc định | 46.534; cũ 45.106, tăng do split khi import blendshape, không tăng triangles |
| Blendshape | 1, cloth only |
| Vertex thiếu weight / quá 4 ảnh hưởng | 0 / 0 |
| Max ảnh hưởng thực tế | 2 |

Không có đo hiệu năng; không kết luận từ FPS Editor.

Kết quả đã chạy:

| Nhóm kiểm tra | Kết quả và giới hạn |
|---|---|
| M1 + M0d regression cũ | PASS sau cập nhật kỳ vọng thời gian đứng lên; movement và luật bóng giữ nguyên |
| Entry/exit, nhả sớm, nhấn lại, spam | PASS, liên tục từ progress hiện tại |
| Pause và snapshot round trip | PASS, không restart chuyển động |
| Jump/dash gates, crouch movement | PASS, 2,2 m/s; không tạo crouch walk cycle mới |
| HIGH đứng/đầu chuyển tiếp | Có hit theo sweep hợp lệ |
| HIGH tham chiếu khi full/đã full | Lượt đi đầu qua trên capsule; **cùng bóng có thể quay lại thấp và hit khoảng 1,042 s** trong fixture |
| HIGH lúc bắt đầu exit | Lượt đầu có thể vẫn đi trên capsule đang thấp; không ép hit hoặc miễn hit theo state |
| HIGH rơi thấp | Hit hợp lệ, HP giảm; fixture gravity video hit khoảng 0,438 s |
| LOW ở full crouch | Hit hợp lệ, video khoảng 0,063 s |
| HIGH đã tiêu thụ damage | Không gây damage mới theo gate cũ |
| Ragdoll sau hit | Pure gameplay test bật M3 xác nhận chuyển Ragdoll; video art không mô phỏng ragdoll PhysX |
| Root, chân, độ dài xương | Unity import samples PASS; không dịch chuyển/xoay/scale Root trong clip |
| Quần và shape key | PASS tại progress 0/0,25/0,5/0,75/1, không xuyên sàn trong mẫu kiểm tra |
| Walk/ThrowReady giữ ngoại hình | PASS toàn bộ vertex tại 14 thời điểm lấy mẫu, max error 0 m |

Hai peer dùng NGO/UTP thực trên loopback, DA topology và fixture Auth/Lobby theo công cụ M1 hiện có: owner write permissions, replicate entry 0,4 và exit 0,7, collider phía đọc, pause khi mất heartbeat lease, đóng băng progress, scoped restore trước ACK, chuyển authority không kéo dài deadline, resume countdown, nhấn lại tiếp tục lên 0,8: PASS. **Chưa kiểm tra Cloud/online, reconnect transport thật hoặc hai máy.**

Unity Editor có exception `UnityEditor.Search.SearchDatabase` lúc startup/domain reload trong log fixture; assertion crouch/network vẫn hoàn tất PASS. Không gọi cả log là sạch lỗi, và không suy từ lỗi Search này thành lỗi gameplay.

## Bàn giao và mức tích hợp

Ảnh/video cuối: `Previews/Review/Male_CrouchFlow_v001_Unity/`. Có 12 ảnh crouch (4 tóc × 3 góc), một ảnh xung đột Raw Mohawk và 11 MP4: real-time hold/release, bản chậm thao tác nhanh/pause/movement, fixture HIGH/LOW ở Front/ThreeQuarter, thêm Raw Mohawk cao nhất chưa hạ. Raw Mohawk cho thấy giao cosmetic với đường bóng tham chiếu; capsule vẫn 0,8 m, cosmetic không có collider. Pixels được ghi trực tiếp từ Unity URP; Blender VSE chỉ mã hóa chúng thành MP4. Khung thô và probe để ở `Previews/Unused/Male_CrouchFlow_v001/` sau khi kiểm tra giải mã video.

Các log/audit ở `docs/Male_CrouchFlow_v001/` của art root. Scripts tái hiện ở `UnityPreview/DD_Male_ExportTrial_v001/Tools/Male_CrouchFlow_v001/`. Code và regression mới nằm trong repository gameplay.

- **Blender:** có file v011 mới; nguồn v010/v009 giữ nguyên, Walk/ThrowReady không sửa.
- **FBX:** model/crouch mới đã xuất; vật liệu URP đi kèm.
- **Unity import / art animation preview:** đã chạy, render và đo như trên.
- **Gameplay crouch code:** đã sửa state/progress/collider trong owner snapshot; pure tests và local two-peer fixture đã chạy.
- **Gắn skinned model vào player chính:** **chưa thực hiện**. Player chính vẫn có capsule visual; scene đang làm việc không bị ghi đè. `M1CrouchVisual` là adapter crouch tối thiểu đã thử trong art preview, không phải full locomotion/throw Animator controller.

Khi nhánh tích hợp model làm tiếp: đặt model tại feet, dưới một nhánh visual scale 1 riêng, cùng cấp với capsule `BodyVisual`; không đặt dưới capsule đang co scale. Gán `Movement`, `Character`, `CrouchPoseSpace`; dùng `ShowCapsuleComparison` để đối chiếu renderer. Adapter lấy `PresentationFeet`, aim và `Snapshot.Crouch.Progress`, không ghi gameplay. Collider vẫn ở player root. Các proxy tóc phải tắt hết trừ một lựa chọn; không thêm collider cho chúng. Giữ Animator root motion OFF, root export đứng yên.

Adapter hiện sở hữu một manual PlayableGraph cho crouch và đặt Animator controller về null. **Không gắn chồng nó lên controller Walk/Throw đang chạy.** Nhánh tích hợp cần ghép sample crouch/progress vào graph locomotion/throw chung, rồi bỏ driver preview độc lập; chưa triển khai bộ ghép đó trong lượt này. Không chuyển thời điểm gameplay ném sang Animation Event.

Giới hạn cần duyệt: visual full crouch còn cao 1,43 m, đỉnh thân/đầu 1,309 m, trong khi capsule cố định 0,8 m. Cả hai cùng dùng progress, nhưng capsule không ôm đúng toàn bộ silhouette. Trong chuyển tiếp cũng có thể có giao visual không trùng hit capsule. Không thể khẳng định mọi giao hình ảnh sẽ khớp hitbox với tỷ lệ, thân thẳng và collider hiện giữ nguyên; chưa tự đổi collider hoặc ép méo thân để che chênh lệch này. Mẫu tóc cao nguyên tỷ lệ concept cũng cần chỉnh riêng. Pose mới và tóc proxy vẫn là bản thử chờ duyệt.

Không sửa UI, network connection flow, package gameplay, luật HIGH/LOW, player prefab, ragdoll physics, điểm/thời điểm nhả bóng hoặc Git workflow. Chưa báo đã tích hợp player, kiểm tra online hoặc hoàn thiện animation gameplay.
