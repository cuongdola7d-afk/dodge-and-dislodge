# Male Rig v005 — crouch vừa phải

Nguồn giữ nguyên: F:\Dodge&Dislodge\DodgeDislodge_Art\Blender\DD_RoundAthlete_Male_Rig_v004.blend
SHA-256: 7d0873c0098295883c59bfa6a670f285fce7afa3ed17831f04ea2480a94388d2
File mới: Blender/DD_RoundAthlete_Male_Rig_v005.blend
Action: DD_Rig_TestPoses_v005_ONLY. Crouch đích là frame **25**, không phải frame chuyển tiếp.

Chỉ chỉnh pose crouch trên bản sao Action. Giữ nguyên mọi Action nguồn, ThrowReady frame 49 và DD_Test_NeutralToThrowReady_v002 (toàn bộ key/handle/interpolation). Neutral và ThrowReady có tọa độ mesh sau modifier và matrix xương trùng nguồn, sai số **0 m**. Step vẫn chỉ là pose kiểm tra. Chưa làm lại video/chuyển tiếp crouch.

So với crouch v003: hạ Hips thêm 5,5 cm, tăng nghiêng về trước từ 10° lên 25°, xoay từ Hips/Spine để thân liền đầu vẫn là một khối trơn. Hai mắt cá cách nhau 0,70 m, mũi chân mở 16°, gối gập 128.7°. Bàn tay đặt trước hông, cổ tay không bị bẻ xuống. Không sửa rest pose, weight, model, màu, hierarchy hoặc kích thước. Root giữ vị trí/hướng/scale 1 trên toàn bộ 97 frame kiểm tra; chiều dài xương giữ nguyên.

| Chiều cao từ sàn (m) | v003 | v005 |
| --- | ---: | ---: |
| Hips control | 0.320000 | 0.265000 |
| Khớp hông/đầu đùi | 0.244309 | 0.201007 |
| Đỉnh thân/đầu | 1.542878 | 1.422217 |
| Chiều cao riêng khối thân/đầu | 1.115246 | 1.178391 |
| Toàn model gồm phụ kiện | 1.633571 | 1.427841 |

v005 cao hơn bản crouch quá sâu v004 khoảng 10.4 cm. Gấu/đáy quần cách sàn 9.5 cm; đế chân Z≈0. Thân không squash hoặc đổi scale. Chân không bị kéo dài.

Kiểm tra mặt giao: chân–thân/quần/gấu, chân–chân, bàn chân–quần, bàn tay/ngón cái–thân/quần không phát hiện giao ở pose đích. Phần trên đùi vẫn bị thân/quần kiểu nhân vật này che một phần; kiểm tra tĩnh chưa bảo đảm biến dạng ở các khung chuyển tiếp. Không thêm hình học để ép pose.

Vẫn **27 mesh export, 20 xương export, 89.608 tam giác sau modifier**, tối đa **2 ảnh hưởng/vertex**, không có vertex thiếu weight. Không thêm controller, collider, ragdoll hoặc rig mới.

## Khoảng hở với bóng HIGH

Đọc source Unity (không sửa): Dodge&Dislodge/Assets/M4c/BallSettings.asset: Diameter=0.3, HighHeight=1.6, Gravity=9.81. Ở cao độ phóng, mép dưới bóng là **1,45 m**; model v005 cao **1.427841 m**, khoảng hở tĩnh **2.22 cm**, giả định import cùng tỉ lệ 1 unit=1 m và cùng mặt sàn.

M0dBallRules.cs dòng 48–50 đặt gravity và cao độ phóng; dòng 140 vẫn áp dụng gravity khi bóng chưa grounded. Vì vậy bóng HIGH rơi thấp dần, không giữ một làn cố định 1,6 m. Pose này nằm dưới bóng ở cao độ phóng, **chưa thể khẳng định né được HIGH ở mọi khoảng cách**. Chỉ kiểm tra trong Blender; chưa kiểm tra prefab/scale/hitbox, animation hoặc gameplay Unity. Collider crouch hiện có trong MovementSettings là 0,8 m; không tự ép model về con số đó và không sửa collider.

Previews: ba góc Crouch_After_Front/Side/ThreeQuarter và ba góc Crouch_Before_v003 tương ứng dùng cùng camera, ánh sáng, mặt sàn; Verify_Neutral và Verify_ThrowReady dùng kiểm tra giữ nguyên. File mở ở frame 25.
