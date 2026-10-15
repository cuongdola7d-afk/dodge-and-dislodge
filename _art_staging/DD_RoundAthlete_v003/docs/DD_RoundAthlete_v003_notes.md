# DD Round Athlete turquoise — v003

Ngày sửa: 16/10/2026 (Việt Nam). Blender 5.2.2 LTS qua Blender MCP.

## Điều chỉnh theo ảnh người dùng gửi

- Sửa dáng bên hông cho đầy đặn, cân đối hơn: thân rộng gần tương đương từ phía dưới băng đô đến cạp quần, chỉ phồng nhẹ ở giữa. Giảm phần bụng quá phình của v002, tăng độ đầy ở vùng vai/đầu và eo. Độ dày riêng thân khoảng 1,010 m.
- Cho băng đô, mặt, mắt, mũi và tai ôm theo thân mới. Giữ thiết kế mảng da mặt rộng của v002. Cạp và quần được tăng chiều sâu để khớp vùng eo đầy hơn; hình chiếu chính diện của quần giữ nguyên.
- Có đúng **3 lọn tóc nâu**, tên `DD_Hair_Tuft_01`, `DD_Hair_Tuft_02`, `DD_Hair_Tuft_03`. Chân tóc đặt phía trước đỉnh đầu, ngay sau mép trên băng đô; ba lọn nghiêng cùng chiều, lớn/nhỏ dần theo ảnh tham khảo.
- **Giữ nguyên cả 10 mesh tay và chân của v002**, gồm cánh tay, khối găng, ngón cái, chân và bàn chân. Đã so sánh tọa độ vertex và transform với bản v002 đã lưu.

## Phục hồi phần lỡ chỉnh

Scene nhận được có thân bị sửa vertex và scale Y=0,9; mảng mặt scale Y=0,95; hai mắt khoảng 0,928/0,94; mũi scale Y=0,91. Đã phục hồi năm object này từ v002 trước khi sửa hình khối, đưa các scale về 1 và chỉnh lại đồng bộ.

Đã lưu scene nhận được trước khi sửa tại:
`F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_v003/Blender/DD_RoundAthlete_before_v003.blend`.

File v001 và v002 trong thư mục art không bị ghi đè.

## Quy ước tạm dùng

Đơn vị Metric, 1 Blender unit = 1 m, unit scale = 1. Kích thước toàn bộ tạm dùng: **rộng 1,4412 × dày 1,1181 × cao 2,0000 m**, từ đế chân đến đỉnh tóc. Kích thước từng object được đo sau modifier trong `DD_RoundAthlete_v003_metrics.json` và custom properties trên `DD_RoundAthlete_ROOT`.

Root tại (0,0,0), mặt đất giữa hai bàn chân; +Z lên, mặt trước −Y, +X là bên trái nhân vật. Các mesh model có rotation=0, scale=1. Bàn chân vẫn hướng −Y, đế tại Z=0.

Chưa có thông số prefab Unity được đối chiếu. Đây là kích thước và trục cho bản nháp Blender; chưa xác nhận scale/import, collider, model offset hoặc điểm phóng bóng trong Unity.

## File và cách xem

- `Blender/DD_RoundAthlete_v003.blend`; scene active **DD_RoundAthlete_v003**.
- Bốn ảnh 1024 × 1024 trong `Previews`: `DD_RoundAthlete_v003_Front.png`, `DD_RoundAthlete_v003_Side.png`, `DD_RoundAthlete_v003_Back.png`, `DD_RoundAthlete_v003_ThreeQuarter.png`.
- Side nhìn từ +X; mặt hướng trái ảnh. Front/Side/Back dùng orthographic ngang; góc 3/4 nhìn từ trước/trái, hơi cao.
- `docs/DD_RoundAthlete_v003_metrics.json`: thống kê từng object.
- Blender Text `DD_RoundAthlete_v003_README`: bản ghi chú này.

Collection `DD_RoundAthlete_Model` chứa 27 mesh và root; các bộ phận vẫn tách riêng, đặt tên rõ ràng. Có 9 vật liệu model, 164.160 tam giác sau modifier, 0 bone. Collection `DD_Preview_Studio` chứa camera/đèn/nền, tách khỏi model; scene gốc `Scene` được giữ riêng. Palette/vật liệu cơ bản tiếp tục theo concept turquoise.

Đã xem lại cả bốn góc render, kiểm tra ba lọn tóc, hình khối bên hông, các chi tiết đi theo thân và sự nguyên vẹn của tay chân. Đây vẫn là model hình khối; chưa rig, animation, skin weight, ragdoll, UV/texture, retopology hoặc test import Unity. Các khối nối có chồng lấn có chủ ý; topology chưa tối ưu runtime.
