# Round Athlete Male — GameReady v001: tối ưu hình học

Ngày làm: 16/10/2026, giờ Việt Nam. Nguồn: `Blender/DD_RoundAthlete_v003.blend`, bản nam đã duyệt đang lưu trên đĩa. File nguồn được đọc và kiểm tra SHA-256 trước/sau; không bị ghi đè.

Blender/MCP không kết nối vì Blender không chạy lúc bắt đầu. Công việc được thực hiện bằng Blender 5.2.2 LTS chạy nền, đọc trực tiếp file nguồn. Không dựng lại nhân vật từ script concept và không thay bằng dữ liệu từ bản nữ.

## Kết quả đếm phần sẽ export

Chỉ đếm 27 mesh trong collection `DD_RoundAthlete_Model`, sau khi tính modifier/curve và triangulate để thống kê. Root không có tam giác. Camera, đèn, nền của `DD_Preview_Studio`, Cube và các object trong scene gốc `Scene` không nằm trong phạm vi export/thống kê.

| Phạm vi | Trước | Sau | Giảm |
| --- | ---: | ---: | ---: |
| Toàn nhân vật | **164.160** | **89.608** | **74.552 (45,41%)** |
| Hai viền quần | **61.440** | **4.200** | **57.240 (93,16%)** |
| Các chi tiết được tối ưu khác | 29.620 | 12.308 | 17.312 |
| 16 mesh giữ nguyên | 73.100 | 73.100 | 0 |

## Danh sách object đã sửa

| Object | Tam giác trước | Tam giác sau | Cách làm |
| --- | ---: | ---: | --- |
| `DD_Shorts_Hem_L` | 30.720 | 2.160 | Giữ 90/1.280 vòng dọc theo độ cong, đủ 12 đỉnh tiết diện |
| `DD_Shorts_Hem_R` | 30.720 | 2.040 | Giữ 85/1.280 vòng dọc theo độ cong, đủ 12 đỉnh tiết diện |
| `DD_Shorts_Waistband` | 4.096 | 2.048 | 128 → 64 vòng quanh cạp, giữ 16 điểm tiết diện |
| `DD_Headband_Coral` | 4.096 | 2.048 | 128 → 64 vòng quanh đầu, giữ 16 điểm tiết diện |
| `DD_Face_EarInset_L` | 1.840 | 440 | Giảm lưới có cấu trúc, giữ các cực và tọa độ mẫu gốc |
| `DD_Face_EarInset_R` | 1.840 | 440 | Như bên trái |
| `DD_Hand_Thumb_L` | 2.976 | 720 | Giảm lưới có cấu trúc, giữ đường cong và cực của ngón cái |
| `DD_Hand_Thumb_R` | 2.976 | 720 | Như bên trái |
| `DD_Hair_Tuft_01` | 3.932 | 1.964 | 48 → 24 điểm tiết diện, giữ cả 41 vòng dọc và đầu/chân tóc |
| `DD_Hair_Tuft_02` | 3.932 | 1.964 | Như lọn 01 |
| `DD_Hair_Tuft_03` | 3.932 | 1.964 | Như lọn 01 |

Không dùng Decimate. Các lưới mới lấy điểm từ hình học thực tế đã duyệt và nối lại thành vòng/quad; không dùng thông số của script dựng cũ để sinh lại hình dáng.

Hai viền được giảm vòng bằng sai số nội suy 0,35 mm. Cách này giữ nhiều vòng hơn ở chỗ cong/gấp và ít vòng ở đoạn thoải, đồng thời giữ nguyên tiết diện 12 cạnh. Viền trái/phải được xử lý độc lập để giữ những khác biệt trong bản đã duyệt.

## Phần giữ nguyên

16 mesh giữ nguyên tọa độ vertex và polygon, được đối chiếu SHA-256: thân, mảng da mặt, hai mắt, hai tai ngoài, mũi, hai cánh tay, hai khối bàn tay chính, hai chân, hai bàn chân và thân quần.

Mảng da mặt hiện vẫn có 23.040 tam giác sau Solidify; thân quần 13.444; thân liền đầu 12.956. Đây là các phần lớn còn giữ nguyên trong bước này. Chưa có ngân sách tam giác chính thức hoặc yêu cầu retopology phục vụ biến dạng.

Giữ nguyên world transform và material slot của cả 27 mesh, 9 material và thông số shader/màu đã duyệt. Giữ unit scale = 1, root/hướng trục cũ, chiều cao **2,0000 m** và bounds toàn bộ **rộng 1,4412 × dày 1,1181 × cao 2,0000 m**. Không đổi scale, collider, cấu hình Unity hoặc vị trí phóng bóng.

## Kiểm tra

- 11 mesh mới không có cạnh non-manifold, cạnh hở hoặc mặt suy biến; normals được tính hướng ra ngoài.
- Đo khoảng cách bề mặt theo hai chiều, tại mọi vertex và tâm polygon của lưới cũ/mới. Viền trái tối đa khoảng **0,315 mm**, viền phải **0,341 mm**; lớn nhất trong tất cả các chi tiết sửa khoảng **0,739 mm**. Đây là sai số tại tập điểm đo, không phải chứng minh sai số liên tục trên toàn bề mặt.
- Bounds của toàn bộ nhân vật khớp nguồn trong dung sai 0,001 mm.
- Render trước/sau trong cùng tiến trình Blender, cùng camera, đèn, world, vật liệu, frame, độ phân giải 1024 × 1024 và color management. Mỗi góc giữ nguyên vị trí camera giữa hai lần render.
- Đã xem cả bốn ảnh ghép trước/sau. Ảnh ghép giữ nguyên pixel từ render, không resample và không dùng AI để sửa hình ảnh.
- File `.blend` cuối được mở lại bằng Blender và đếm lại tam giác sau modifier.

## File để duyệt

- `Blender/DD_RoundAthlete_Male_GameReady_v001.blend`, scene active cùng tên.
- `Previews/Male_GameReady_v001_Front_Compare.png`.
- `Previews/Male_GameReady_v001_Side_Compare.png`.
- `Previews/Male_GameReady_v001_Back_Compare.png`.
- `Previews/Male_GameReady_v001_ThreeQuarter_Compare.png`.
- Tám render gốc trong `Previews`, hậu tố `_Before.png` và `_After.png` cho từng góc.
- `docs/Male_GameReady_v001_metrics.json`: số liệu trước/sau theo object, sai số đo và kết quả kiểm tra.
- `docs/Male_GameReady_v001_before.json`: audit nguồn và SHA-256.

Trong Blender, Text `Male_GameReady_v001_EXPORT_MANIFEST` liệt kê chính xác 27 mesh sẽ export. Text `Male_GameReady_v001_METRICS` và `Male_GameReady_v001_README` chứa số liệu và ghi chú này. Root cùng các mesh export được chọn khi lưu; collection studio nằm riêng và không tính vào thống kê.

Tên file GameReady theo yêu cầu của người dùng; phạm vi hoàn thành của bản này là **tối ưu hình học để duyệt**. Chưa rig, animation, skin weight, UV/atlas, kiểm tra biến dạng, xuất FBX hoặc thử import Unity. Chưa khẳng định đủ mọi điều kiện để thay trực tiếp vào prefab gameplay.
