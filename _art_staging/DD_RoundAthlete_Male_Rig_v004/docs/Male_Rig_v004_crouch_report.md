# Male Rig v004 — Low Crouch tĩnh

Nguồn v003 giữ nguyên: F:\Dodge&Dislodge\DodgeDislodge_Art\Blender\DD_RoundAthlete_Male_Rig_v003.blend
SHA-256: c8a6e5f83f3c4149d18ff238976eb552f4d8707f488dbc7fa984408b0fef683f
Scene hiện tại có trạng thái chưa lưu; đã chụp bản dự phòng LiveScene_before_low_crouch.blend trong thư mục staging trước khi chỉnh. Các thay đổi trong model hiện tại được giữ.

File: Blender/DD_RoundAthlete_Male_Rig_v004.blend
Action: DD_Rig_TestPoses_v004_ONLY, Crouch tĩnh frame **25**. Chỉ đổi pose tại frame 25 trên bản sao Action; mọi Action nguồn, ThrowReady frame 49 và clip ThrowReady v002 giữ nguyên. Không tạo lại video.

Đã thử nhiều tổ hợp độ hạ hông, góc nghiêng, hướng gập hông, vị trí bàn chân và gối. Pose chọn là thấp nhất không giao các cặp mesh kiểm tra trong phạm vi thử; không tuyên bố là cực tiểu toán học cho mọi tư thế bất kỳ. Những mẫu thấp hơn đã chạm sàn hoặc xuyên quần/gấu.

Thông số pose: Hips hạ 0.455 m so với đứng; gập từ Hips và giữ Spine/Head cùng góc nghiêng 28°. Hip.L/R thu thêm 15°, gối gập khoảng 134.5°. Mắt cá cách nhau 0,700 m, mũi chân xoay ngoài 16°. Hai tay hạ theo thân, tay phải dịch nhẹ ra ngoài để ngón cái không xuyên thân. Root gameplay giữ nguyên vị trí, xoay và scale 1; mọi đoạn xương giữ chiều dài gốc.

| Chiều cao từ sàn (m) | v003 trước | v004 sau |
| --- | ---: | ---: |
| Hips control | 0.320000 | 0.185000 |
| Ổ khớp đùi/hông | 0.244309 | 0.108720 |
| Đỉnh thân/đầu | 1.542878 | 1.324186 |
| Toàn nhân vật gồm tóc | 1.633571 | 1.324186 |

Toàn nhân vật thấp hơn khoảng 30.9 cm. Ở góc nghiêng này, đỉnh khối thân gần trùng điểm cao nhất toàn model; tóc không còn là phần cao nhất. Gấu/đáy quần còn cách mặt sàn khoảng 3.7 mm. Đế chân ở Z=0 với sai số dưới 0,000001 m. Plane preview được đưa từ Z=-0,004 về Z=0 để thể hiện tiếp xúc đúng; plane này không export.

Không đổi dữ liệu mesh, màu, weight, rest pose hoặc hierarchy. Khối thân/đầu giữ rigid transform; không squash/scale, không kéo dài chân. Vẫn **20 xương export, 89.608 tam giác sau modifier, 27 mesh**, tối đa **2 ảnh hưởng/vertex**, không có vertex thiếu weight.

Kiểm tra bảo toàn: Neutral và ThrowReady có tọa độ mesh sau modifier và matrix xương khớp trạng thái đầu phiên, sai số **0 m**. Toàn bộ Action nguồn giữ nguyên keyframe/interpolation/handle. Root đứng yên trên 97 frame Action mới. Chưa kiểm tra chuyển tiếp Low Crouch hoặc Unity; không đổi collider, launch point hay animation gameplay.

Kiểm tra giao mặt ở Crouch: chân–thân/quần/gấu, chân–chân, bàn chân–quần, bàn tay/ngón cái–thân/quần đều không phát hiện giao. Gốc cánh tay vẫn chôn nhẹ tại điểm nối như nguồn. Đây là crouch rất sâu: phần lớn đùi bị quần che và quần gần sàn; không đánh giá tư thế thăng bằng động/vật lý. Muốn hạ thêm cần xem lại quần và khả năng gập của model, thay vì tiếp tục hạ hông xuyên sàn.

Previews: Male_Rig_v004_Crouch_Before/After_Front/Side/ThreeQuarter.png; bổ sung Verify_Neutral.png và Verify_ThrowReady.png. Ba góc trước/sau dùng cùng camera, ánh sáng và sàn. File mở ở frame 25 để duyệt pose tĩnh.
