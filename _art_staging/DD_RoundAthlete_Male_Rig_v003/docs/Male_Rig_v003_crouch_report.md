# Male Rig v003 — Crouch tĩnh

Nguồn giữ nguyên: F:\Dodge&Dislodge\DodgeDislodge_Art\Blender\DD_RoundAthlete_Male_Rig_v002.blend
SHA-256 nguồn: b42a971d6ddeb56affb9ac7fc97ae92a8c277175a8e1437fe5adda3bdffcdbde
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
| Hips control (đầu xương Hips) | 0.420000 | 0.320000 |
| Ổ khớp đùi/hông (đầu Thigh.L/R) | 0.378900 | 0.244309 |
| Đỉnh thân/đầu từ sàn | 1.635927 | 1.542878 |
| Độ cao riêng khối thân/đầu theo Z | 1.123591 | 1.115246 |
| Toàn nhân vật gồm tóc | 1.720125 | 1.633571 |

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
