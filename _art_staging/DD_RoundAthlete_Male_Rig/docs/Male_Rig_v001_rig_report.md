# Round Athlete Male Rig v001 — kiểm tra trong Blender

File: DD_RoundAthlete_Male_Rig_v001.blend
Nguồn giữ nguyên: DD_RoundAthlete_Male_GameReady_v001.blend
SHA-256 nguồn: c6ea0825e29dbb11a633c0bbbfe19eed4447ed9e386f0ed25c118e8a17fba10c

- 27 mesh export, 20 xương export, 0 xương chỉ phục vụ điều khiển. Rig FK trực tiếp; chưa có IK.
- 89.608 tam giác sau toàn bộ modifier, không tính ground/camera/light hoặc scene khác.
- Vertex chưa gán weight: 0; tối đa 4 ảnh hưởng/vertex, chuẩn hóa tổng weight. Kiểm tra cả mesh sau modifier.
- Skinning linear blend, không bật Preserve Volume riêng của Blender.
- Trung tính cao 2,000 m; crouch thử cao 1.675326 m (khoảng 1.675 m). Hai chân chạm sàn, thân không bị ép nhỏ để đạt collider 0,8 m.
- Giữ nguyên dữ liệu hình học, material slots, modifier gốc, transform, màu và kích thước của bản duyệt.
- Mặt, mắt, mũi, tai, tóc và băng đô theo Head. Sai số rigid transform dưới 0,00001 m trong các pose thử.

Hierarchy tái sử dụng cho bản nữ:
```
Root
  Hips
    Spine
      Head
        Clavicle.L/R
          UpperArm.L/R
            ForeArm.L/R
              Hand.L/R
    Hip.L/R
      Thigh.L/R
        Shin.L/R
          Foot.L/R
```
Clavicle theo Head vì vai gắn trên khối thân/đầu liền của nhân vật. Root tại mặt sàn; Root và armature object không dịch chuyển/xoay trong toàn bộ frame 1–97. Quy ước Blender: Z lên, mặt hướng -Y, +X là bên L.

Action DD_Rig_TestPoses_ONLY dùng key Constant, giữ các pose để kiểm tra: neutral frame 1; crouch 25; chuẩn bị ném 49; bước chân 73; về neutral 97. Đây chưa phải animation gameplay và không có root motion. File mở ở frame 1.

Các phần cần duyệt:

- Khớp vai/khuỷu có nếp gấp nhẹ khi gập nhiều; vẫn dùng linear blend phù hợp kiểm tra export Generic.
- Gấu quần mở và hơi loe khi crouch/bước chân; xem ảnh Crouch_Front và Crouch_Side. Trong các pose thử không phát hiện giao mặt chân–quần, chân–thân, tay–thân hoặc tay–quần tại bàn tay. Gốc cánh tay chôn vào thân như nguồn, đây là điểm nối có chủ ý.
- Thân giữ dáng quả trứng trong cả bốn pose (sai số so với rigid transform dưới 0,00001 m). Head chưa xoay độc lập với Spine trong action thử; cần kiểm tra bổ sung nếu animation sau này yêu cầu xoay đầu mạnh.

Ảnh Previews/Male_Rig_v001_Neutral.png, _Crouch.png, _ThrowReady.png, _Step.png; bổ sung _Crouch_Front.png và _Crouch_Side.png. Cùng camera 3/4, ánh sáng và tỉ lệ ảnh cho bốn pose chính.

Chỉ kiểm tra trong Blender 5.2.2 LTS, chưa kiểm tra Unity. Chưa xuất FBX, chưa làm ragdoll, chưa đổi collider hoặc project Unity. Manifest liệt kê chính xác armature/mesh export và loại studio khỏi export.
