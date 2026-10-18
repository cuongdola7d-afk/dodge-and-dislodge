# HIGH hai pha — 18/10/2026

## Hành vi đã đổi có chủ đích

HIGH đang tấn công giữ tâm bóng ở độ cao cấu hình từ lúc phóng đến lần phản xạ
tường sân đầu tiên. Sau đó dùng gravity/phản xạ/sàn như trước. LOW chịu gravity
ngay từ lúc phóng. Damage vẫn phụ thuộc sweep capsule và các gate hiện có;
**không có miễn HIGH khi crouch**.

Nếu HIGH trúng player trước tường, attack được tiêu thụ và bóng trở thành Free.
Phản ứng va chạm player, gravity của Free và cơ chế thu hồi giữ nguyên; không khóa
độ cao bóng Free sau khi đã trúng người. Đây là ranh giới vòng đời attack hiện có,
không thêm lượt damage hoặc điều kiện miễn hit.

## Tái hiện trước sửa

Chạy trực tiếp `M2BallRules.Pickup/Throw` và `M0dBallRules.Step` bằng Unity,
với asset gameplay `Assets/M4c/BallSettings.asset`, không dự đoán từ video:

| Đại lượng | Kết quả trước sửa |
|---|---|
| Charge / tốc độ phóng | 1 s / 22 m/s |
| Tâm bóng lúc phóng | (-4,480; 1,600; 0) m |
| Chân player đích | (5; 0; 0) m |
| Capsule / progress crouch | cao 0,8 m; bán kính 0,35 m; progress = 1 |
| Thời điểm hit | 0,413173 s |
| Tâm bóng tại hit | (4,609814; 0,762659; 0) m |
| Vận tốc tại hit | (22; -4,053220; 0) m/s |
| Lịch sử trước hit | 0 lần tường, chưa chạm sàn |
| Kết quả | HP 3 → 2; Ragdoll; loại bóng vẫn HIGH |

Nguyên nhân: `M0dBallRules.Advance` áp dụng gia tốc rơi ngay cho mọi bóng chưa
Grounded. Charge trong `M2BallRules.Throw` vốn chỉ lerp tốc độ min/max và nhân
modifier găng; không thêm góc/vận tốc phóng dọc. Vì vậy HIGH rơi vào capsule trước
tường là kết quả của quy tắc quỹ đạo cũ, không phải crouch bị bỏ qua hay hair hitbox.

## Triển khai

- `M0dBallSnapshot.HoldsHighHeight` là **property suy từ dữ liệu đã replicate**:
  Attack, High, WallBounces = 0, chưa chạm sàn. Không thêm field wire hoặc timer.
- `M0dBallRules.Advance`: gia tốc bằng 0 trong pha trên. `Position.y` được xác định
  một lần ở Fire; không đọc lại vị trí người ném/config độ cao trong lúc bay.
  Không tích lũy vận tốc rơi ngầm. Gravity được lưu trong snapshot như trước.
- `Fire`: loại sai số Y nhỏ trong aim HIGH đã qua validation, chuẩn hóa trên XZ.
  `M2BallRules.Throw`: scale hướng đã chuẩn hóa bằng tốc độ charge; LOW giữ phép
  tính cũ. Mọi mức charge có cùng độ cao và hướng phóng HIGH.
- Collision vẫn chọn tiếp xúc sớm nhất giữa tường, sàn và capsule. Sau Advance đến
  điểm tường và phản xạ, `WallBounces` tăng; phần thời gian còn lại tiếp tục Advance
  với gravity. Bật tường sau đó không reset số lần hoặc độ cao.
- Fire/Reset và vòng đời Held/Absent/Free hiện có xác định lại property; không có
  cờ thứ hai cần khôi phục. Snapshot round trip, late join và takeover đều đọc cùng
  dữ liệu authority; mesh hiển thị không quyết định pha/hit.

Giữ nguyên `Hit`, trừ HP, ledger mỗi shot, ownership, M3 ragdoll, collider player,
bán kính bóng, thời gian crouch, tốc độ base/sprint/dash, model/weight/actions.

## Cấu hình và giới hạn hình học

| Asset | Tham số đang dùng |
|---|---|
| `Assets/M4c/BallSettings.asset` | LowHeight 0,45; HighHeight 1,60; Diameter 0,30; Gravity 9,81; WallRestitution 1; Restitution 0,45 |
| `Assets/M2/BallLoopSettings.asset` | MinimumSpeed 12; MaximumSpeed 22; ChargeSeconds 1 |
| `Assets/M4b/UtilitySettings.asset` | GloveMultiplier 1,3; GloveChargeSeconds 0,5 → 15,6–28,6 m/s |
| `Assets/M4c/MovementSettings.asset` | capsule đứng 1,8; crouch 0,8; radius 0,35; thời gian crouch hiện có |

Không đổi giá trị asset trong lượt này. SlowSpeed/FastSpeed trong BallSettings phục
vụ đường Fire test cũ; đường ném gameplay dùng min/max trong BallLoopSettings và
modifier M4b. Tham số tốc độ/độ cao tiếp tục chỉnh được, chưa chốt balance.

Ở mặt sàn y=0 hiện tại, mép dưới HIGH = 1,60 − 0,15 = **1,45 m**, cao hơn capsule
full crouch **0,65 m**. Đổi cấu hình làm mép dưới thấp hơn đỉnh capsule có thể gây hit
hợp lệ; phải đánh giá hình học, không thêm miễn hit. Khi nhảy/ở cao, so tọa độ world
thực tế của capsule. HIGH không tự ngắm/chỉnh cao độ theo đối thủ.

Visual crouch 1,43 m và tóc còn là giới hạn presentation đã báo trước; cosmetic
không tham gia hitbox. Việc sửa quỹ đạo này không thay silhouette hoặc collider.

## Kiểm tra đã chạy

**Pure rules trong Unity:** 913 kiểm tra gồm charge 0/50/100%, có/không găng,
khoảng cách 2/10 m, hướng thẳng/chéo, HIGH level, standing/partial-entry/partial-exit
và full crouch, first-wall remainder với outer step 0,25/0,02/1⁄60/1⁄120 s,
multiple walls tốc độ stress 400 m/s, player/tường cùng outer step, spent attack,
LOW gravity, reset/new shot, snapshot và pause/takeover. MaxStep vật lý vẫn giữ
giá trị gameplay 1⁄120 s; không khẳng định đã thử mọi cấu hình timestep.

Regression M0d, M1Crouch, M2, M4b đều PASS, bao gồm charge/input/găng/Free/pickup,
ngưỡng tốc độ, một lần damage và các gate. Ca cũ yêu cầu HIGH rơi trước tường được
đổi thành HIGH **sau tường**, vì yêu cầu gameplay đã thay đổi.

**Play Mode native + NGO/UTP loopback:** dùng scene M6b, prefab M1Player/model thật,
hai NetworkManager, RPC pickup/throw, match/HP/ragdoll thực; metadata Auth/Lobby và
input là fixture. Đã kiểm tra:

- Ba mức charge: HIGH qua full crouch không hit; reader nhận cùng pha level.
- HIGH trúng đứng: y hit **1,600 m**, vy = 0, wall = 0; một HP và ragdoll.
- HIGH bắn vào tường rồi rơi/nảy sàn thấp: hit crouch ở y **0,392782 m**, wall = 1;
  HP giảm một lần, Kind vẫn High, native ragdoll và hồi phục chạy bình thường.
- LOW hit crouch ở y **0,440267 m**; cơ chế sát thương giữ nguyên.
- Pause qua mất heartbeat, freeze snapshot ở cả pha level và sau tường; ACK/countdown
  rồi resume đúng pha. Không đổi lease hoặc timeout.
- Một observer NGO/UTP vào muộn trong lúc pause nhận đúng snapshot đang rơi.
- Chuyển authority thật sang peer B trong recovery, snapshot bóng giữ nguyên;
  resume không khôi phục level. Sau kiểm tra trả lại writer của fixture.

Video có **703 frame nguồn**, khoảng **35,714 s**. Trong 129 frame pha level,
sai số tâm y so với 1,6 m tối đa 2,4e-8 m, vy luôn bằng 0.
Camera quay sau FinishFrameRendering, không tự Advance bóng hoặc sample animation.
Đường đỏ là lịch sử vị trí authority; mesh bóng hiển thị dùng interpolation sẵn có
nên có thể trễ đường đỏ. HUD ghi charge yêu cầu, y, velocity, phase, walls, HP,
capsule và crouch progress. File JSONL giữ dữ liệu nguồn.

**Chưa kiểm tra online hai máy/Relay hoặc input phím chuột thật trong lượt này.**
Không có kết luận FPS từ Editor có readback/ghi PNG. Unity SearchDatabase còn log
exception khi startup; không thuộc simulation. Lượt test đầu gặp giới hạn stack
do lồng nhiều bộ test có snapshot lớn; đã tách call stack và chạy lại PASS.

## Bàn giao / chạy lại

- Build mới: `Dodge&Dislodge/Builds/M6bWindows_20261018_HIGH_v001`.
- Build PASS, GUID `6eedc1944f7b46d8bb01dab094eb72fd`. Kiểm tra DLL sau build
  xác nhận `Advance` gọi `HoldsHighHeight`; SHA256 DLL:
  `db0ac2d7aca7bd697ebc98cfe095186cce858e7853c15fb751a7ff1ddf52efda`.
- Video: `_art_staging/HighFlight_v001/Previews/Unity_HIGH_TwoPhase_v001_Owner_Side.mp4`
  và bản `Reader_Side.mp4` ngắn kiểm tra pha level từ reader.
- Bản video để duyệt cũng được lưu tại
  `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Review/HIGH_Flight_v001_Unity`.
- Bằng chứng: `_art_staging/HighFlight_v001/before.txt`, `regression.txt`,
  `high_network_results.txt`, `audit.json`, `native2.log`, `Runtime/frames.jsonl`.
- Code test: `HighFlightChecks.cs`, `HighFlightRegressionChecks.cs`,
  `HighFlightNativeChecks.cs`; mở batch qua `M1MaleGameplayChecks.RunHighFlightBatch`
  với `-dd-male-check high-flight` và `-dd-male-evidence <folder mới>`.
- Bộ quay cũ thêm chế độ HIGH HUD/trail/camera; chế độ quay cũ vẫn giữ mặc định.
- `M6bCurrentBuildTools` ghi thêm policy HIGH và hash source vật lý trong manifest.

Copy **nguyên thư mục build mới** sang laptop, đóng build cũ và tạo phòng mới.
Layout ball snapshot không đổi, nhưng quy tắc mô phỏng đã đổi: **mọi client phải
cùng phiên bản**, kể cả Editor. Không dùng lại build `..._Crouch` cho test HIGH mới.

## Animation để lượt sau

Crouch tại chỗ đã được người dùng xác nhận khá ổn. Còn crouch di chuyển, đồng bộ
nhịp walk/run với gameplay, thử cảm giác tốc độ base/sprint, animation dash và
socket/pose cầm-ném. Không sửa các phần này trong lượt HIGH.
