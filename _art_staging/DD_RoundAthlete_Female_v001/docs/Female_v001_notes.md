# Round Athlete — Female v001

Tạo ngày 16/10/2026 (Việt Nam) trong Blender 5.2.2 LTS qua Blender MCP. Một nhân vật nữ ở tư thế đứng, dựa trực tiếp trên scene đang mở và đã được người dùng duyệt.

## Nguồn và bảo toàn chỉnh sửa thủ công

Đã lưu nguyên trạng scene hiện tại vào `Blender/DD_RoundAthlete_v003.blend` trước khi Save As thành `Blender/DD_RoundAthlete_Female_v001.blend`. Không mở lại một bản model cũ để thay thế scene, không chạy lại script sinh thân/tay/chân trước đây.

Đã đối chiếu SHA-256 của tọa độ vertex, polygon, world transform và các material slot của **24 mesh được giữ lại** với bản chụp scene hiện tại: tất cả trùng khớp. Bao gồm thân quả trứng, mặt, mắt, mũi, tai, tay chân, băng đô, quần và viền quần. Các chỉnh sửa thủ công của người dùng trên những phần này được giữ nguyên. Chỉ ba lọn tóc nam được thay bằng kiểu tóc nữ mới.

Ảnh chính: `Preferences/Three-pose round athlete in navy skort.png`. Thư mục tham chiếu thực tế tên **Preferences**, không phải References. Ba hình được dùng làm tham khảo của cùng một nhân vật; bản này chỉ có một nhân vật đứng.

## Phần mới và cách chỉnh riêng

Collection `DD_RoundAthlete_Model` chứa các phần chung và các collection con:

| Collection | Object / nội dung |
| --- | --- |
| `DD_Female_Hair` | `DD_Female_Hair_CrownCap`, `DD_Female_Hair_Bang_01/02/03`, `DD_Female_Hair_HighPonytail`, `DD_Female_Hair_Tie_Coral` |
| `DD_Female_Skirt` | `DD_Female_Skirt_Pleats`, `DD_Female_Skirt_HemCream` |
| `DD_Female_Lashes` | `DD_Female_Lashes_L`, `DD_Female_Lashes_R` |
| `DD_Female_InnerShorts` | Quần và hai viền ống quần gốc: `DD_Shorts_Shell`, `DD_Shorts_Hem_L/R` |

- Tóc nâu có ba mảng mái vuốt mềm, phần tóc ôm đỉnh đầu, đuôi ngựa buộc cao và dây coral riêng. Đuôi ngựa được nối chìm vào phần tóc trên đầu để tránh khe hở; các chỗ nối tóc có chồng lấn có chủ ý.
- Hai object lông mi là Bezier curve, mỗi mắt có hai sợi; có thể chỉnh trực tiếp các control point và độ dày. Màu dùng chung vật liệu mắt hiện có.
- Váy navy có **12 ly**, viền kem là mesh riêng. Hai phần giữ modifier thickness để dễ chỉnh. Vùng gần ngón cái có độ lõm nhẹ để chừa khoảng hở, không sửa tư thế hoặc hình học tay.
- Cạp navy gốc `DD_Shorts_Waistband` được giữ nguyên và làm cạp váy. Quần bên trong vẫn có hình học/vật liệu như scene đã duyệt, được che bởi váy khi đứng, có thể chọn qua collection riêng. Chưa kiểm tra crouch hoặc biến dạng.

Toàn bộ phần mới dùng các material đang có trong scene; không thay bảng màu hoặc shader của phần đã duyệt. Băng đô coral/cam và khuôn mặt giữ nguyên.

## Kích thước và phạm vi

| Thông số | Giá trị |
| --- | --- |
| Đơn vị | Metric, unit scale = 1; 1 Blender unit = 1 m |
| Chiều cao toàn bộ | **2,0000 m**, đúng chiều cao scene đã duyệt |
| Bounds toàn bộ: rộng X × dày Y × cao Z | **1,4412 × 1,4038 × 2,0000 m** |
| Thân/tay chân | Giữ nguyên geometry và transform của scene gốc; chiều sâu tăng trong bounds toàn bộ là do đuôi ngựa |
| Root / hướng | `DD_RoundAthlete_ROOT` tại (0,0,0), +Z lên, mặt trước −Y |
| Model | 32 mesh + 2 curve lông mi; 9 vật liệu; 246.318 tam giác sau đánh giá modifier/curve; 0 bone |

Chưa đối chiếu prefab Unity; chưa tối ưu topology/runtime. Bước này chỉ model và vật liệu cơ bản: chưa rig, animation, skin weight, UV/texture, ragdoll, crouch hoặc import Unity. Chiều cao được giữ bằng cách chỉnh riêng phần tóc mới, không scale lại nhân vật gốc.

## Kiểm tra

- Đã kiểm tra trực quan chính diện, bên hông, phía sau và góc 3/4.
- 14 phép kiểm tra giao cắt bề mặt của váy/viền váy với thân, hai cánh tay, hai khối găng và hai ngón cái: không phát hiện giao cắt.
- 24 phép kiểm tra các phần tóc với cánh tay/khối găng: không phát hiện giao cắt. Tóc ôm đầu và chân tóc nối vào đầu có chồng lấn có chủ ý.
- Đối chiếu nguyên trạng 24 mesh gốc và chiều cao 2 m. Bounds của curve được đo từ mesh đã đánh giá để tránh bounding box thô của Bezier.
- Kiểm tra có một nhân vật nữ trong scene active, không có armature hoặc animation mới. Studio camera/đèn/nền ở collection riêng.

Đây là kiểm tra tư thế đứng tĩnh; không chứng minh váy/tóc không xuyên nhau khi chạy hoặc crouch sau này.

## File bàn giao

- `Blender/DD_RoundAthlete_Female_v001.blend`; scene active `DD_RoundAthlete_Female_v001`.
- `Previews/Female_v001_Front.png`.
- `Previews/Female_v001_Side.png` (nhìn từ +X, mặt hướng trái ảnh).
- `Previews/Female_v001_Back.png`.
- `Previews/Female_v001_ThreeQuarter.png` (từ trước/trái, hơi cao).
- `docs/Female_v001_metrics.json` và `docs/Female_v001_source_audit.json` lưu phép đo/đối chiếu.
- Text `Female_v001_README` trong file Blender chứa ghi chú này.

Preview 1024 × 1024, Eevee, Standard view transform, exposure −1 EV. Ba góc Front/Side/Back orthographic ngang; góc 3/4 orthographic hơi cao. `DD_Preview_Studio` có thể bật trong viewport khi cần; studio vẫn render bình thường.

Bản chụp scene trước khi tạo nữ và bản dự phòng file gốc trước khi lưu nằm trong `_art_staging/DD_RoundAthlete_Female_v001/Blender` thuộc workspace dùng cho tác vụ này.


## Chỉnh váy ngắn hơn

Rút ngắn váy 20%: từ 0,325 m còn 0,260 m, nâng gấu 0,065 m. Giữ cạp, ly và viền kem; giảm nhẹ độ xoè gần tay để tránh giao cắt. Quần trong giữ nguyên và lộ nhẹ dưới gấu theo lựa chọn của người dùng. Chỉ sửa hai object DD_Female_Skirt_Pleats và DD_Female_Skirt_HemCream. Đã kiểm tra lại 14 cặp giao cắt với thân/tay và cập nhật bốn preview.
