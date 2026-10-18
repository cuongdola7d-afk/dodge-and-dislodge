# Camera và điều khiển hướng nhìn — bản thử v001

Ngày 2026-10-18. Đối chứng: build `M6bWindows_20261018_Locomotion_v001`; source trước sửa nằm tại `_art_staging/CameraControls_v001/baseline`. Không sửa clip, rig, tốc độ, kích thước sân/bóng, collider, thời gian crouch/jump/dash hoặc sát thương.

## Camera

`M1Prototype.BroadcastCamera = true`: perspective cố định bên biên Z âm, nhìn vào giữa sân; hai nửa sân vẫn trái/phải. Pitch 35°, FOV dọc 48°, margin sân 0,8 m. Tự tính khoảng cách theo aspect để bao toàn sân 24 × 16 m và khoảng cao 0–4,2 m, giữ khoảng trống trên/dưới. Không dùng vị trí player và không thu nhỏ model.

Quay lại camera cũ: tắt `BroadcastCamera` trên component **M1 movement HUD and fixed camera** trong scene. Nhánh orthographic cũ, pitch 60°, `FramingHeight=7` và công thức framing cũ vẫn nguyên. Các thông số mới là cấu hình thử, chưa chốt.

## Input và facing

- WASD được chiếu theo hướng camera xuống mặt phẳng sân; input chéo chuẩn hóa. Snapshot chỉ truyền hướng/vận tốc world; peer không đọc camera hoặc chuột cục bộ để tính lại.
- **C dash**, Alt không dash. Đã tìm trong source input hiện hành, không thấy chức năng khác dùng C; cập nhật fence hồi phục và Help frontend. Các gate crouch/sprint/dash vẫn ở simulation rules cũ.
- Không charge: nhìn theo input movement hợp lệ, đứng yên giữ hướng cuối; chuột không xoay nhân vật.
- Charge chỉ đổi facing theo chuột **sau** `M2ChargeState.Update` xác nhận Active hoặc release hợp lệ. Rejected charge không bật chế độ aim. Ray chiếu xuống plane Y=0, không raycast trúng mesh. Dùng `M0dArena.MouseOverUi` để phân biệt HUD hiện hành với panel debug ẩn.
- Movement Update chạy trước charge Update. Khi đang charge, movement giữ facing; sau khi charge được xét, M2 lấy hướng chuột và cập nhật `Snapshot.Aim`, rồi gửi RPC với biến `throwAim` riêng. Sau khi gửi mới trở lại facing movement. RPC đã chụp hướng và motion, nên cập nhật WASD sau đó không thay hướng yêu cầu ném.
- Cancel, mất bóng, pause và body gate dùng luồng charge hiện có. Dash đang chạy giữ hướng dash đã chụp. Jump không đổi quỹ đạo vì facing.

`Snapshot.Aim` vẫn là facing gameplay, được root/model, marker và bóng cầm dùng chung. Trong charge nó cũng là mouse aim. Hướng yêu cầu ném là giá trị riêng tại release, không thêm trường wire mới. Không sửa hand socket, độ cao/offset phóng, thời điểm accept throw hay Animation Event. Presentation locomotion hiện có tiếp tục dùng velocity tương đối với facing snapshot.

## File thay đổi

- `M1CameraControls.cs`: toán camera, input trên plane, facing và phím C.
- `M1Prototype.cs`: camera trial/legacy và plane aim/UI.
- `M1Movement.cs`: input camera-relative, facing movement và publish facing charge hợp lệ.
- `M2Prototype.cs`: chốt aim sau gate, gửi trước khi trở lại facing movement.
- `M6aFrontend.cs`, `M6bMatchUi.cs`, `Assets/M6b/UI/Match.uxml`: Help, input fence và nhãn HUD C.
- Editor `CameraControlsChecks.cs`, `CameraControlsNativeChecks.cs`, routing fixture `M1MaleGameplayChecks.cs`; HUD của recorder `M1GameplayTrialCapture.cs` thích ứng perspective.

## Kiểm tra và bàn giao

Đã PASS compile/build; geometry camera và phép chiếu aim tại mép/góc sân ở 1920×1080, 1366×768, 1280×800, 1024×768; chuẩn hóa hướng chéo và basis camera ở nhiều yaw; facing khi đứng yên/di chuyển/charge; charge bị từ chối; các regression crouch, charge LOW/HIGH và HIGH hai pha. Binding C/Alt đã đối chiếu source runtime, chưa xác minh bằng phím vật lý. Thử key event tổng hợp trong Edit Mode không bắt được edge ổn định và đã loại khỏi kết luận PASS.

Play Mode native (`native5.log`, `camera_native_results.txt`) đã PASS hai peer NGO/UTP localhost: movement theo camera và facing movement, camera cố định, charge LOW/HIGH trong khi đi ngang, peer nhận facing, hướng bóng release không bị movement facing ghi đè, jump/dash trong khung, LOW hit vào ragdoll, recovery đổi generation và pause/resume giữ hướng. Test charge dùng `M2ChargeState` cùng plane projection và publisher facing rồi gửi RPC thật; không gọi chuỗi `M2Prototype.Update` bằng phím/chuột thật. Video là input có kịch bản, Auth/Lobby metadata giả lập, không phải online hai máy.

Recorder 960×540 dùng hàm framing production ở aspect 16:9; tắt riêng vòng auto-framing của component trong fixture vì GameView batch có aspect khác. Không sửa camera hoặc aspect production để quay clip. Video offscreen đọc camera sau renderer update, không bao gồm UI Toolkit HUD sản phẩm; chữ trên video là HUD bằng chứng.

Probe chạy build ẩn ở 1366×768 tới bước kiểm tra bounds của HUD nhưng ảnh backbuffer bị đen (`UI_1366x768/render.txt`), nên **không coi đây là kiểm tra hình ảnh HUD đạt**. Cần mở build bình thường để kiểm tra tương tác HUD/frontend, aim sát UI và input C/Alt bằng thao tác thật. Không tự chiếm chuột/phím của người dùng. Chưa kiểm tra toàn bộ overlay, input vật lý hoặc online hai máy trong lượt này.

## File bàn giao

- Build: `Dodge&Dislodge/Builds/M6bWindows_20261018_CameraControls_v001/DodgeDislodge.exe`, Unity 6000.6.5f1, GUID `9909d09a3d88470780b8791eb2e9c3b4`. Copy toàn bộ folder khi thử trên laptop; dùng cùng bản ở hai máy. Build locomotion đối chứng được giữ nguyên.
- Video 20,55 giây: Art `Previews/Review/CameraControls_v001_Unity/Unity_CameraControls_v001_Owner_Gameplay.mp4`; ảnh `Camera_Review_30.png`, `Camera_Review_160.png`, `Camera_Review_210.png`. Video 24 fps được resample theo realtime, không thay timeScale. Đã decode và xem ảnh lấy từ video.
- Evidence: `_art_staging/CameraControls_v001/camera_controls_checks.txt`, `camera_native_results.txt`, `native5.log`, `Runtime/frames.jsonl`, `Previews/video_manifest.json`, `build.log`.
- Với 16:9, vị trí camera khoảng `(0, 17.01, -21.29)` m, nhìn về `(0, 2.1, 0)`; ở 16:10 khoảng `(0, 18.13, -22.89)`. Vị trí thay đổi khi resize để giữ framing, không đi theo nhân vật.

Các lượt fixture lỗi ban đầu lưu riêng trong log và `Runtime_FixtureFix`; chúng không phải kết quả cuối. Các asset URP bị build preprocess ghi lại đã được phục hồi từ bản sao trước build. Không đổi schema snapshot, mesh/animation, collider, tốc độ hoặc luật bóng/sát thương. Để quay lại toàn bộ camera/input đối chứng, dùng bản sao source và UXML trong `baseline`; chỉ tắt BroadcastCamera sẽ đổi góc nhìn, vẫn giữ phím C và quy tắc facing mới.
