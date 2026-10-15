# DD Round Athlete turquoise — v002

Ngày sửa: 16/10/2026 (Việt Nam), Blender 5.2.2 LTS qua Blender MCP. Bản sửa từ v001 theo bốn ảnh người dùng đính kèm: bàn tay, hướng bàn chân, hình khối bên hông và mảng da mặt.

## Thay đổi

- Bàn tay lớn hơn: khối găng tròn, rộng/dày khoảng 1,5 lần và cao khoảng 1,3 lần bản v001, thu nhỏ về phía cổ tay. Ngón cái lớn, tách rõ ở phía trong. Giữ tên `DD_Hand_L/R` và `DD_Hand_Thumb_L/R`.
- Bàn chân: chuyển trục dài từ ngang X sang trước −Y, cùng hướng khuôn mặt. Hai bàn chân song song, cổ chân ở gần gót và đế thấp nhất tại Z=0. Mỗi bàn chân rộng khoảng 0,128 m, dài 0,272 m, cao 0,087 m. Giữ tên `DD_Foot_L/R`.
- Thân: tăng độ phồng ở giữa, thu dần về cạp quần và đỉnh đầu để bên hông có đường cong dạng quả trứng. Độ dày riêng thân tăng từ 0,817 m lên 1,078 m. Đã cho băng đô, mắt, mũi, tai và gốc tay đi theo thân mới.
- Mảng da mặt: mở rộng từ khoảng 0,612 m lên 0,791 m; đường đáy cong chữ U nông và góc bo rộng, hai bên ôm theo thân. Chiều cao mảng mặt khoảng 0,472 m. Giữ tên `DD_Face_PeachPanel`.

Tiếp tục dùng palette turquoise, peach, navy, coral, cream và brown từ concept `Preferences/Turquoise character trio in navy shorts.png`. Ảnh Meshy và ảnh người dùng gửi được dùng để tham khảo hình khối. File v001 vẫn giữ riêng để so sánh.

## Kích thước tạm, chưa đối chiếu prefab Unity

| Thông số | Giá trị |
| --- | --- |
| Đơn vị | Metric, 1 Blender unit = 1 m, unit scale = 1 |
| Toàn bộ model: rộng X × dày Y × cao Z | **1,4412 × 1,1776 × 2,0000 m** |
| Riêng thân liền đầu: rộng × dày × cao | **1,0837 × 1,0784 × 1,0534 m** |
| Root | `DD_RoundAthlete_ROOT`, (0,0,0), giữa hai bàn chân trên mặt đất |
| Trục | +Z lên; trước −Y; +X là bên trái nhân vật |
| Transform | Rotation = 0, scale = 1; hình khối đã ghi vào tọa độ vertex |

Các số này chỉ dành cho bản nháp. Chưa xác minh chiều cao/collider, offset, forward, điểm phóng bóng hoặc quy cách import Unity; không thay các mốc bóng gameplay 0,45 m / 1,6 m để khớp model.

## File và scene

- `Blender/DD_RoundAthlete_v002.blend`; scene active **DD_RoundAthlete_v002**.
- `Previews/DD_RoundAthlete_v002_Front.png`.
- `Previews/DD_RoundAthlete_v002_Side.png` — nhìn từ +X, mặt hướng về bên trái ảnh.
- `Previews/DD_RoundAthlete_v002_Back.png`.
- `Previews/DD_RoundAthlete_v002_ThreeQuarter.png` — từ trước/trái, hơi cao.
- `docs/DD_RoundAthlete_v002_metrics.json`: kích thước và số tam giác từng object.
- Blender Text `DD_RoundAthlete_v002_README` và custom properties trên root lưu ghi chú/kích thước.

Collection `DD_RoundAthlete_Model` có 26 mesh được đặt tên theo bộ phận, cùng root. Các bộ phận thân, mặt, tay chân, quần, tóc, băng đô vẫn tách riêng. Có 9 vật liệu model, 158.692 tam giác sau modifier, 0 bone. `DD_Preview_Studio` chứa đèn/camera/nền phục vụ preview, tách khỏi model; scene gốc `Scene` được giữ riêng.

## Kiểm tra và giới hạn

Đã xem lại cả bốn góc render 1024 × 1024; kiểm tra hướng bàn chân −Y, đế trên mặt đất, chân nối vào bàn chân, tay nối vào khối găng, mảng mặt và các chi tiết đi theo thân mới. Đã đo bounds với modifier, kiểm tra transform và mở lại file đã lưu.

Đây vẫn là model hình khối với vật liệu cơ bản: chưa rig, skin weight, animation, ragdoll, UV/texture, retopology cho game hoặc test import Unity. Những chỗ nối khối có chồng lấn có chủ ý; số polygon hiện tại chưa tối ưu runtime. Preview dùng Eevee, Standard view transform, exposure −1 EV; ba góc Front/Side/Back orthographic ngang, góc 3/4 orthographic hơi cao.
