# Male Rig v006 — crouch thẳng thân

File mới: Blender/DD_RoundAthlete_Male_Rig_v006.blend
Nguồn giữ nguyên: F:\Dodge&Dislodge\DodgeDislodge_Art\Blender\DD_RoundAthlete_Male_Rig_v005.blend
SHA-256 nguồn: 8816f7acca3280079d4f125cb980963d94fa1cf17b6ea01e11be388ec7de4256
Action: DD_Rig_TestPoses_v006_ONLY. Crouch đích tại frame **25**.

Chỉ sửa crouch trên bản sao Action: bỏ góc nghiêng trước 25° của v005, giữ Hips/Spine/Head thẳng như Neutral (0° thêm so với rest); hạ Hips từ Z=0,265 m về 0,190 m. Chỉnh khớp hông và chân để đỡ thân, gối mở; mắt cá cách nhau 0,70 m, bàn chân mở 16° và chạm sàn. Gối gập 133.5°. Hai tay đặt phía trước hông; điều chỉnh đích cổ tay cho phù hợp thân thẳng, không kéo dài cánh tay.

| Cao độ/chiều cao (m) | v005 | v006 |
| --- | ---: | ---: |
| Hips control | 0.265000 | 0.190000 |
| Khớp hông/đầu đùi | 0.201007 | 0.148900 |
| Đỉnh thân/đầu từ sàn | 1.422217 | 1.428641 |
| Chiều cao riêng khối thân/đầu | 1.178391 | 1.053398 |
| Toàn nhân vật gồm tóc | 1.427841 | 1.550000 |

Toàn nhân vật v006 cao 1,55 m, vẫn thấp hơn crouch v003 (1,633571 m) khoảng 8,4 cm. Đỉnh thân/đầu ở 1,428641 m, tóc ở 1,55 m. Đáy/gấu quần cách sàn 5.95 cm. Không scale root/xương, squash thân, sửa mesh hoặc rest pose để ép chiều cao. Đã thử hạ thêm: ở 1,50 m toàn model, quần chỉ cách sàn khoảng 8,5 mm; hạ sâu hơn phát sinh xuyên sàn và chân/bàn chân–quần. Giữ mức 1,55 m để dáng và khoảng hở hợp lý. Đùi trên vẫn bị khối thân/quần che một phần do tỉ lệ đã duyệt.

Kiểm tra tại pose đích không phát hiện giao mặt ở các cặp chân–thân/quần/gấu, chân–chân, bàn chân–quần, bàn tay/ngón cái–thân/quần. Gốc tay chôn tại điểm nối như nguồn. Chưa kiểm tra lại các khung chuyển tiếp, chưa dựng video mới.

Giữ nguyên hình học, vật liệu/màu, weights, rest pose và hierarchy. Root đứng yên, scale 1 trên 97 frame kiểm tra. Vẫn **27 mesh, 20 xương export, 89.608 tam giác sau modifier**, tối đa **2 ảnh hưởng/vertex**, không vertex thiếu weight. Chiều dài mọi đoạn xương giữ nguyên.

Neutral frame 1 và ThrowReady frame 49 có mesh sau modifier/matrix xương trùng nguồn, sai số **0 m**. Toàn bộ Action nguồn và clip DD_Test_NeutralToThrowReady_v002 giữ nguyên keyframe, interpolation và handle. Step vẫn chỉ là pose kiểm tra. Không sửa Unity, collider, ragdoll hoặc launch point.

## Kiểm tra với HIGH

Theo source đã đọc: tâm bóng HIGH lúc phóng 1,6 m, bán kính 0,15 m, mép dưới 1,45 m. Thân/đầu v006 thấp hơn mép dưới khoảng 2.14 cm; tóc cao hơn mép dưới khoảng 10.0 cm. **Toàn silhouette chưa nằm dưới bóng HIGH ở cao độ phóng.** Không tự thay kiểu tóc hoặc squash model để đạt con số. M0dBallRules còn áp dụng Gravity=9.81 lên HIGH, nên quỹ đạo giảm độ cao. Chưa thể xác nhận né HIGH về mặt gameplay; cần kiểm tra prefab/scale/hitbox trong Unity. Model Blender chưa được kiểm thử Unity.

Previews gồm After_Front/Side/ThreeQuarter và Before_v005_Front/Side/ThreeQuarter dùng cùng camera, đèn và sàn. Verify_Neutral/ThrowReady ghi lại tư thế được bảo toàn. File mở ở frame 25. Không coi Action này là clip gameplay hoàn chỉnh.
