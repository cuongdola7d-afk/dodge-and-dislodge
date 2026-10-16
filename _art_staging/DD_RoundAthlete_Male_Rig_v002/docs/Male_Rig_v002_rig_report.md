# Male Rig v002 — chỉnh Crouch / ThrowReady

Nguồn: F:\Dodge&Dislodge\DodgeDislodge_Art\Blender\DD_RoundAthlete_Male_Rig_v001.blend
SHA-256 nguồn giữ nguyên: 172f6c82fdbe003dd7d1299b545a142d860a12e82d3ba71bb88f3f4656f4271a
Kết quả: Blender/DD_RoundAthlete_Male_Rig_v002.blend

Đã xác nhận trước khi sửa: file đang mở là v001, Action DD_Rig_TestPoses_ONLY, Neutral 1 / Crouch 25 / ThrowReady 49 / Step 73 / NeutralEnd 97. Preview Crouch và ThrowReady cũ được render lại từ file đã lưu; cả hai khớp từng pixel với PNG cũ (max pixel error = 0). Vì vậy preview cũ phản ánh pose đã lưu, không phải trạng thái tạm chưa key.

Ảnh mục tiêu thực tế: Preferences/crouch-target.png và Preferences/ThrowReady_Target.png (khác thư mục/tên References được nhắc trong yêu cầu).

Action chính mới: DD_Rig_TestPoses_v002_ONLY. Giữ mốc pose như trên, key Constant để duyệt từng tư thế. Thêm hai Action kiểm tra chuyển tiếp: DD_Test_NeutralToCrouch_v002 và DD_Test_NeutralToThrowReady_v002, 49 frame tại 24 fps, đạt pose tại frame 37 và giữ đến 49. Video dài 2,042 giây, H.264 MP4, 768×768. Các clip đã bake vào 20 xương FK, không cần IK runtime hoặc controller export. Đường giải hai đoạn dùng để tạo pose, không thay rest pose.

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
| Neutral | 1 | 1.878641 | 2.000000 | 1.053398 |
| Crouch | 25 | 1.635927 | 1.720125 | 1.123591 |
| ThrowReady | 49 | 1.837254 | 1.949761 | 1.075418 |
| Step | 73 | 1.877254 | 1.989761 | 1.075418 |

Crouch cao gồm phụ kiện 1.720125 m, cao hơn pose cũ 1,675 m do ưu tiên mở gối và đọc dáng. Đỉnh thân/đầu vẫn 1.635927 m: **chưa đạt collider crouch 0,8 m và chưa xác nhận né được HIGH**. Không bóp mesh hoặc đổi collider để ép chiều cao.

Kiểm tra: 4 pose chính và 49 frame của từng clip chuyển tiếp; không phát hiện giao mặt ở bàn tay/ngón cái–thân/quần, chân–thân/quần/gấu. Có giao có chủ ý tại gốc cánh tay, giống bản đứng nguồn; số liệu nằm trong metrics. Đế chân Crouch/ThrowReady sai lệch sàn dưới 0,000001 m tại các frame kiểm tra. Root giữ nguyên vị trí/xoay/scale ở 97 frame Action chính và 49 frame mỗi clip. Khối trứng khớp rigid transform với sai số dưới 0,000001 m.

Giới hạn cần duyệt:

- Khối thân/đầu liền được giữ cứng theo Head. Lấy đà thể hiện ở hông, Spine và vị trí girdle vai; **chưa có xoay thân nhìn thấy độc lập dưới đầu đứng yên**. Đây là giới hạn có chủ ý của bản này để giữ dáng quả trứng, cần duyệt thêm nếu muốn thể hiện twist thân rõ hơn.
- Còn nếp gấp nhẹ ở vai/khuỷu với linear blend; gấu quần gập nhẹ theo đùi. Chưa kiểm thử góc gập ngoài các pose/đoạn chuyển tiếp này.
- Đây là pose và clip kiểm tra rig, chưa là clip gameplay LOW/HIGH hoàn chỉnh; Step chưa là Walk.
- Chỉ kiểm tra Blender 5.2.2 LTS; chưa kiểm tra hoặc sửa Unity, collider, launch point, release timing hay ragdoll.

Previews: 12 PNG (Neutral/Crouch/ThrowReady/Step × Front/Side/ThreeQuarter), cùng ánh sáng và camera tương ứng. Hai video: Male_Rig_v002_NeutralToCrouch.mp4 và Male_Rig_v002_NeutralToThrowReady.mp4. Hướng side/3⁄4 chọn bên phải nhân vật để thấy tay cầm bóng. File mở ở Neutral, frame 1.
