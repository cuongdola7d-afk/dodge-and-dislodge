# Crouch preview v002 — sửa tóc treo khi crouch

Ngày 2026-10-17. **Bản model vẫn là v011; v002 là phiên bản preview/driver**, không phải một pose crouch hoặc rig mới.

> **Đính chính phạm vi:** video ở báo cáo này dùng Editor `SubmitRenderRequest`/gọi `Tick` trực tiếp, không chứng minh Ctrl Play Mode đã được thử. [Xác minh v003](male-hair-playmode-v003.md) bổ sung đối chứng với đúng cờ scene cũ, input Play Mode thực và số đo live; dùng báo cáo đó cho kết luận hiển thị tóc hiện tại.

## Nguyên nhân xác nhận

Vòng cũ trong `M1CrouchVisual.Sample()` khởi tạo manual PlayableGraph và chỉ cấu hình những `SkinnedMeshRenderer` đang active. `DDCrouchPreview.SelectHair()` ẩn các lựa chọn bằng `GameObject.SetActive(false)`, nên Mohawk, Twin Buns và Curls bị bỏ sót khi cấu hình `forceMatrixRecalculationPerRender`. Kiểm tra v003 cho thấy scene đã lưu `updateWhenOffscreen=true` cho cả các tóc ẩn; không được nói cả hai cờ của chúng đều false. GPU trong `SubmitRenderRequest` có thể giữ ma trận skinning cũ dù CPU `BakeMesh` trả pose đúng. Đối chứng v003 xác nhận hiện tượng này với đúng cờ ban đầu, nhưng **không tái hiện tóc treo trong normal Play Mode với vòng adapter cũ được khôi phục**.

Sửa `GetComponentsInChildren<SkinnedMeshRenderer>(true)` để cấu hình cả tóc inactive: `updateWhenOffscreen=true`, `forceMatrixRecalculationPerRender=true`. Không đổi animation, bone, rest pose, bind pose, weight hoặc geometry tóc để che lỗi render.

## Kiểm tra thực tế

Phép chẩn đoán ban đầu bên dưới **chủ động tắt cả hai cờ cập nhật** để tái hiện cache cũ, rồi bật lại tại cùng pose, dùng material magenta tạm trong ảnh Unity 960×540. Đây là ca có kiểm soát, không phải chạy nguyên trạng scene cũ hoặc Ctrl Play Mode:

| Đo | Pixel Y của đỉnh tóc |
|---|---:|
| Dự kiến từ các vertex CPU đã project qua cùng camera | 338,977 |
| Ca chẩn đoán tắt cả hai cờ, GPU giữ pose trước | 419 |
| Sau sửa | 338 |

Sai lệch cũ khoảng 80 pixel; sau sửa dưới 1 pixel. Geometry CPU không đổi giữa hai ảnh. Ảnh chẩn đoán nằm trong `Previews/Unused/Male_CrouchFlow_v002/Diagnostics/`; material magenta không được lưu vào model hoặc scene duyệt.

V003 đã bổ sung ca offscreen=true/force=false đúng scene cũ: vẫn 419 px so với dự kiến 338,977; bật force trả 338 px. Đồng thời đã kiểm tra input thật, first-visible-frame, pause, di chuyển/aim và số đo trên instance chạy; xem báo cáo v003, không suy các kết quả đó từ bài chẩn đoán ban đầu.

Đã đổi qua lại CurrentHair/Mohawk/TwinBuns/Curls và sample progress 0 → 1 → 0,25 → 0,75 → 0 → 0,5 → 1 → 0. Vertex tóc giữ nguyên tọa độ tương đối với Head, sai số số học lớn nhất dưới 0,001 mm. Cả bốn renderer đều được cấu hình cập nhật skinning, kể cả lúc ẩn.

Đọc hình học trong Blender xác nhận tóc hiện tại và các proxy đều weight 100% Head. Kiểm tra tiếp xúc giữa các phần cho thấy mọi nhóm tóc nối với đầu trực tiếp hoặc qua khối tóc nền/lọn kề, bao gồm các khối Raw. Không cần ghép mesh hoặc kéo lại gốc tóc. Các báo cáo cụ thể:

```
DodgeDislodge_Art/docs/Male_CrouchFlow_v002/
  hair_gpu_regression.json
  blender_hair_roots_v011.json
  blender_hair_contact_graph_v011.json
  unity_import_audit.json
  unity_raw_hair_study.json
  unity_ball_preview_results.txt
```

25 file nguồn/FBX/vật liệu đối chiếu với manifest bàn giao trước không đổi hash. Blender v011, Walk, NeutralToThrowReady, pose crouch, blendshape quần, kích thước và bảng màu giữ nguyên. Tam giác vẫn 89.608, xương export 20, tối đa 2 ảnh hưởng/vertex; source model không cần tạo bản v012 khi chỉ sửa viewer.

## Bản dùng để duyệt

Project art vẫn là `F:/Dodge&Dislodge/DodgeDislodge_Art/UnityPreview/DD_Male_ExportTrial_v001`.

- Scene mới: `Assets/Scenes/DD_Male_CrouchFlow_v002.unity`.
- 11 video và 13 ảnh đã render lại: `Previews/Review/Male_CrouchFlow_v002_Unity/`.
- Bắt đầu với `Unity_HoldRelease_RealTime_Camera_ThreeQuarter.mp4`.
- Xem `Unity_RawMohawk_Conflict_RealTime_Camera_ThreeQuarter.mp4` để đối chiếu đoạn tóc từng bị treo. Raw Mohawk vẫn là khối thử cao, chưa phải cosmetic được duyệt; đỉnh crouch 1,609 m còn vướng đường HIGH tham chiếu, nhưng tóc đã đi theo đầu đúng.
- Bộ preview v001 có lỗi được giữ riêng ở `Previews/Unused/Male_CrouchFlow_v001/Review_Superseded_HairGPU/`. README tại đường dẫn review cũ trỏ sang v002 để tránh dùng nhầm.
- Khung hình thô v002 và probe ở `Previews/Unused/Male_CrouchFlow_v002/`.

Video lấy pixels từ Unity URP qua Editor `SubmitRenderRequest`; Blender VSE chỉ mã hóa MP4. Đã giải mã kiểm tra đủ frame, 960×540 và 24 fps. Crouch/đổi tóc/đảo chiều/pause/HIGH/LOW trong bộ này được điều khiển bằng script theo bước, không phải thao tác input Play Mode trực tiếp. Video Play Mode thật được bàn giao riêng ở v003.

## Phạm vi giữ nguyên

Không thêm miễn hit HIGH. Bóng thấp vẫn hit capsule theo luật cũ; cosmetic không có collider. Không sửa capsule, timing crouch, gameplay authority, player prefab, network, package hoặc project settings trong lượt sửa tóc này.

Chỉ kiểm tra render trong Unity art preview và skinning/hình học như trên. Không chạy lại mạng vì logic gameplay không thay đổi; bằng chứng loopback ở báo cáo v001 vẫn có phạm vi cũ. Chưa gắn rig vào player chính hoặc kiểm tra online. Visual full crouch vẫn cao 1,43 m với tóc hiện tại, capsule giữ 0,8 m; giới hạn silhouette/collider trong [báo cáo v001](male-crouch-flow-v001.md) vẫn áp dụng.
