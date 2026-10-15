# DD Round Athlete turquoise — v001 blockout

Ngày dựng: 16/10/2026 (Việt Nam). Dựng và render trực tiếp trong Blender 5.2.2 LTS qua Blender MCP.

## Phạm vi

Model hình khối đầu tiên, tư thế đứng để duyệt thiết kế, với vật liệu màu cơ bản. Có 26 object mesh trong collection `DD_RoundAthlete_Model`, cùng root `DD_RoundAthlete_ROOT`.

Chưa có rig, skin weight, animation, ragdoll, UV/texture, retopology cho game, export FBX hoặc kiểm tra trong Unity. Các phần tay/bàn tay, chân/bàn chân và tóc/thân có chồng lấn có chủ ý ở bản hình khối. Topology hiện tại dùng để duyệt hình dáng, chưa phải mesh để biến dạng hoặc chạy trong game.

## Nguồn thiết kế

- Đã đọc `docs/DodgeDislodge_Project_Handoff_2026-10-15.md`.
- Concept chính: `Preferences/Turquoise character trio in navy shorts.png`, nhân vật đứng mặc quần shorts. Giữ thân liền đầu hình quả trứng, mặt đào không có miệng, hai mắt navy, mũi nhô, tai đào, tay/chân turquoise mảnh, quần navy viền kem, hai lọn tóc nâu và băng đô coral.
- `Meshy_Front.png`, `Meshy_Side.png`, `Meshy_Back.png`, `Meshy_ThreeQuarter.png`, `Meshy_Below.png`: chỉ tham khảo độ dày, các góc và cách khối nối nhau. Không sao chép lọn tóc thứ ba hoặc viền mặt kép của Meshy.
- Đã xem các ảnh concept còn lại trong `Preferences` để phân biệt biến thể; bản này không dùng skort, tóc đuôi ngựa hoặc phụ kiện bổ sung.
- Thư mục tham chiếu thực tế tên là **Preferences**, không phải References. Hình khối phía sau và dưới quần là diễn giải tạm từ các ảnh; cần duyệt tiếp.

## Kích thước TẠM DÙNG

Chưa có thông số prefab Unity được bàn giao/đối chiếu. Các số sau là giả định cho bản nháp, không phải thông số gameplay hay quy cách đã chốt.

| Thông số | Giá trị |
| --- | --- |
| Đơn vị | Metric, 1 Blender unit = 1 m, unit scale = 1 |
| Cao toàn bộ, từ đáy bàn chân đến đỉnh tóc | **2.0000 m** |
| Rộng toàn bộ, gồm tay/bàn tay | **1.3689 m** |
| Dày toàn bộ, gồm mũi | **0.9107 m** |
| Riêng thân liền đầu: rộng × dày × cao | **1.0393 × 0.8167 × 1.0534 m** |
| Gốc/root | (0, 0, 0), mặt đất giữa hai bàn chân |
| Hướng trong Blender | +Z lên; mặt trước −Y; +X là bên trái nhân vật |
| Transform model | Root và các mesh rotation = 0, scale = 1; tỉ lệ đã ghi vào tọa độ vertex |

Không dùng hướng trục Blender trên như một cam kết import Unity. Khi có prefab, cần xác minh chiều cao/collider, model offset, hướng forward, vị trí phóng bóng và pipeline vật liệu trước khi quyết định scale hoặc export. Không thay các mốc bóng 0.45 m / 1.6 m để phù hợp bản nháp này.

## Object và vật liệu

`L/R` là bên trái/phải theo nhân vật.

| Bộ phận | Object |
| --- | --- |
| Thân liền đầu | `DD_Body_HeadTorso` |
| Mặt | `DD_Face_PeachPanel`, `DD_Face_Nose` |
| Mắt | `DD_Face_Eye_L`, `DD_Face_Eye_R` |
| Tai | `DD_Face_Ear_L/R`, `DD_Face_EarInset_L/R` |
| Tay | `DD_Arm_L/R`, `DD_Hand_L/R`, `DD_Hand_Thumb_L/R` |
| Chân | `DD_Leg_L/R`, `DD_Foot_L/R` |
| Quần | `DD_Shorts_Shell`, `DD_Shorts_Waistband`, `DD_Shorts_Hem_L/R` |
| Tóc | `DD_Hair_Tuft_01`, `DD_Hair_Tuft_02` |
| Băng đô | `DD_Headband_Coral` |

Có 9 vật liệu model dùng Principled BSDF: turquoise, peach, warm peach, navy, waistband navy, cream, eye ink, brown, coral. Không dùng ảnh texture hoặc tài nguyên ngoài. Scene model có **141,252 tam giác sau khi đánh giá modifier**, **0 bone**; chưa có ngân sách polygon chính thức và chưa tối ưu runtime. Chi tiết theo object nằm trong `DD_RoundAthlete_v001_metrics.json`.

## Mở và kiểm tra

- Mở `Blender/DD_RoundAthlete_v001.blend`, chọn scene **DD_RoundAthlete_v001** nếu cần. Đây là scene đang active khi lưu.
- Collection `DD_RoundAthlete_Model` chỉ chứa model và root. `DD_Preview_Studio` chứa camera, đèn và mặt nền phục vụ kiểm tra; không phải bộ phận nhân vật.
- Scene ban đầu `Scene` với Cube/Camera/Light được giữ lại riêng.
- Blender Text `DD_RoundAthlete_v001_README` chứa bản ghi chú này; root cũng có custom properties về kích thước và hướng.
- Render preview: Eevee, Standard view transform, exposure −1 EV; 1024 × 1024 px. Ba góc Front/Side/Back dùng camera orthographic ngang; ThreeQuarter dùng orthographic nhìn từ trước/trái và hơi cao. `Side` nhìn từ +X.
- Bốn ảnh trong `Previews`: `DD_RoundAthlete_v001_Front.png`, `DD_RoundAthlete_v001_Side.png`, `DD_RoundAthlete_v001_Back.png`, `DD_RoundAthlete_v001_ThreeQuarter.png`.

Đã kiểm tra trực quan cả bốn góc, sửa thân xuyên quần, mặt bị thân che và khe hở chân/bàn chân; đo bounds model với modifier. Kết quả chỉ xác nhận file 3D và preview ở bước hình khối, chưa xác nhận import, gameplay hoặc online.
