# M1 — chuyển động và camera

Project: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`.
Scene: `Assets/Scenes/M1MovementPrototype.unity`.
Build: `Builds/M1Windows/DodgeDislodge.exe`, Development Windows x64.
Unity 6000.6.5f1, NGO 2.13.3, Multiplayer Services 2.3.3. Giữ package, Cloud và billing hiện có.

## Mở và chơi thử

1. Mở project trên, mở scene M1 (hoặc menu Dodge & Dislodge → M1 → Open movement prototype). Giữ scene M0dBallSpike để đối chiếu.
2. Play trong Editor, tạo phòng bằng profile mặc định `m0a_editor`. Windows dùng profile khác:
   ```powershell
   & '.\Builds\M1Windows\DodgeDislodge.exe' -dd-profile m1_windows -dd-name PlayerB
   ```
   Chạy từ thư mục Unity project. Hai bên cần Authentication ID khác nhau; đổi tên không tạo ID khác.
3. Windows nhập mã. Mở M0d TEST PANEL [+] ở bên có authority → **TEST: set Playing**; prototype chưa chạy vòng đấu tự động. Thu panel lại để nhìn sân. HP ban đầu 3/3; dùng nút authority restore HP/reset ball để lặp phép thử.
4. Click sân rồi dùng các phím dưới đây. WASD cùng hướng thế giới/camera ở cả hai phía, không đảo trục cho slot phải. Camera cố định 60°, nhìn cả sân; không follow capsule.
5. Esc mở Room Controls, chỉ chặn input của mình. Keep Playing hoặc Esc đóng menu, sau đó nhấn phím mới để điều khiển. Gameplay/timer của đối phương vẫn chạy.

| Điều khiển | Tác dụng |
|---|---|
| WASD | Đi bộ; chéo được chuẩn hóa |
| Giữ Shift + di chuyển | Sprint, tiêu stamina; đứng yên không tiêu |
| Giữ Ctrl | Crouch, đổi collider và giữ bàn chân |
| Nhấn Space | Jump một lần, không nhảy kép/giữ để lặp |
| Nhấn Alt | Dash theo WASD; nếu không di chuyển thì theo aim |
| Chuột trên sân | Ngắm; marker trắng trên capsule. Qua UI/ra ngoài sân giữ aim trước |
| Click trái / phải | TEST ném sệt / bổng. Không có nhặt/tích lực M2 |
| V | TEST chọn 12/22 m/s, lựa chọn cục bộ trước khi ném |
| R / nút reset ball | TEST xóa bóng đang hoạt động, giữ HP |
| M1 [+], M0d [+], room [+] | Mở/thu debug; click UI không ném |

HUD M1: HP hai slot, stamina cục bộ, cooldown dash, pause/reconnect/countdown. Debug mở thêm speed, feet, grounded, crouch/sprint/jump/dash, action progress, collider, revision/epoch. Có thể thu cả ba panel; nên thử cửa sổ từ 1280×720 trở lên để đọc UI.

## Thông số và tương tác

Inspector: `Assets/M1/MovementSettings.asset`; cấu hình bóng riêng ở `Assets/M1/BallSettings.asset`. Không chỉnh gravity bóng để chỉnh jump.

| Thông số mặc định | Giá trị |
|---|---|
| Walk / sprint / crouch | 4,5 / 7 / 2,2 m/s |
| Stamina / drain / hồi | 3 đơn vị; drain 1/s khi sprint có input; hồi 0,5/s sau 1s ngừng sprint (6s từ cạn tới đầy) |
| Capsule | Bán kính 0,35 m; đứng 1,8 m; crouch 0,8 m; root tại bàn chân |
| Jump | Parabol riêng: apex bàn chân 1,4 m tại 0,5s; đáp đất ở 1s |
| Dash | 2,5 m / 0,15s; cooldown 3s tính từ bắt đầu |
| Giới hạn | Sân 20×12; slot trái x≤-0,35, phải x≥0,35; cách biên bằng bán kính |
| Bước chuyển động | Tối đa 1/120s |
| Camera | Orthographic 60°, toàn thể tích sân y=0…7m, margin 0,8m; khung giữ nguyên khi shrink về sau |
| Mesh peer | Làm mượt vị trí với hằng số 0,06s; root/collider dùng snapshot mới nhất |
| Bóng | .3m; 12/22m/s; sệt .45m/bổng1.6m; gravity9,81; wall restitution1; floor restitution.45; floor drag.8; cutoff8 |

Ưu tiên edge trên sàn: **dash > jump > crouch > sprint > walk**. Dash chốt hướng lúc bắt đầu, tự đứng thẳng; không steer, không miễn sát thương. Jump tự đứng thẳng, steer ngang tốc độ walk; Ctrl/Shift không tác dụng tới khi đáp đất. Crouch thắng sprint. Nhấn jump/dash trên không bị bỏ, không queue để tự thực hiện lúc đáp. Stamina cạn chuyển walk; phải nhả Shift rồi giữ lại mới sprint tiếp khi có stamina, tránh giật đổi sprint/walk quanh ngưỡng cạn. Stamina có thể hồi trong jump/dash theo delay thường. Menu dừng input mới nhưng động tác đã bắt đầu và các timer tiếp tục; chỉ pause/recovery/countdown toàn trận mới đóng băng tiến trình.

Chỉ ném khi idle/walk/crouch và Playing, có cả hai snapshot/ACK hợp lệ. Sprint/jump/dash, pause/countdown/MatchEnd chặn tại caller và RPC authority. Chưa có charge nên không có release tạo cú ném trễ. Edge gameplay trên frame đầu sau menu/focus/pause bị bỏ, giữ phím Space/Alt/chuột không tự lặp.

Crouch/jump né bằng capsule .7m thực tế, không có cờ invulnerable. Bổng rơi theo gravity nên vẫn có thể hit crouch khi đã thấp; jump có thể trúng bổng. Target đang dash được quét tương đối giữa hai pose; quyết định hit không dùng mesh interpolation. M0d giữ luật tường phản xạ còn sát thương; sàn thực tế đánh dấu floor touched, giảm tốc; chỉ sau sàn và độ lớn vận tốc ≤8 mới thành Free; hit tiêu damage ngay, đúng 1HP.

## Snapshot và authority

M1Player riêng không dùng NetworkTransform đồng thời: một owner-write NetworkVariable chứa room/Auth/epoch/revision, feet/velocity/aim, grounded/crouch/jump/dash/sprint/exhaustion, geometry, stamina/delay, cooldown và tham số/progress động tác đang chạy. Nhận snapshot trước OnNetworkSpawn và áp dụng root/collider trước render. NGO khóa player ownership như M0a; authority match/ball vẫn theo DA session owner.

Recovery M0c bổ sung motion mỗi stable Auth slot. Writer lưu snapshot mới nhất đã nhận; lúc pause chốt cả hai vào lease. Takeover lấy lease hiện có, giữ deadline 15s. Rejoin áp snapshot vào đúng player owner/Auth/slot, đổi epoch, phục hồi collider/timer rồi mới ACK. Authority so toàn motion với snapshot giữ (trừ epoch/revision) trước chấp nhận ACK; countdown 3s vẫn đóng băng. Resume tiếp tục phần động tác còn lại. Ngắt trong countdown tăng epoch, không dùng ACK/input cũ.

Giới hạn: snapshot không thể cứu frame owner chưa gửi tới peer. Vị trí là owner-authoritative, chưa có server chống cheat hoặc lag compensation/rollback; hit do một match authority quyết định từ pose mới nhất và swept relative path. Nội suy tuyến tính giữa pose nhận được chưa chứng minh né tốc độ cao dưới jitter/loss. Nếu không còn peer giữ authority, không giả lập state/kết quả authoritative. Mất mạng thật, kill và hai máy/hai mạng vẫn chưa được xác nhận.

API đối chiếu với source package đã cài: NGO Owner-write/Everyone-read, RpcInvokePermission, player ownership và serialization; CapsuleCollider height/radius/center. [NetworkVariable](https://mp-docs.dl.it.unity3d.com/netcode/current/basics/networkvariable/index.html), [ownership NGO 2.13](https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.13/manual/terms-concepts/ownership.html).

## Kết quả tự động thực sự đã chạy

- Unity compile và validate scene/prefab/config M1 trong project cô lập: đạt.
- Core M1: walk/chéo/sprint/drain/refill/idle; crouch giữ chân; jump 1,4m/1s, double jump/dash trên không bị chặn; dash 2,5m/.15s/cooldown3s; cả hai nửa/biên; CanThrow; pause không đổi revision/timer; room/Auth/epoch; serialize motion toàn recovery; takeover giữ deadline/progress: đạt.
- Geometry với 22m/s: standing high hit, crouch high miss/low hit, jump low miss/high hit, dash tương đối swept không xuyên; mỗi hit ≤1HP: đạt. Fixture gravity0 để cô lập hình học; regression M0d riêng vẫn dùng gravity/drag mới.
- Camera: corners toàn thể tích sân y0…7 ở 16:9,4:3,portrait1:2: đạt.
- Hai peer **NGO/UTP loopback thật, metadata Auth/Lobby giả lập**: owner permission, late snapshot, pose/collider peer, restore sai room/Auth bị từ chối; freeze partial jump/dash, stamina/delay/cooldown; takeover giữ deadline, phục hồi collider trước ACK, countdown/resume, đúng 2 capsule: đạt. Đây không phải Cloud reconnect.
- Regression M0a/M0b/M0c/M0d: đạt room lifecycle 9 nhóm, stable slots/HP/revision/clock/snapshot/authority; stale callbacks/timeout/forfeit/countdown interruption; luật bóng mới, replay/multi-hit, cả chiều12/22 qua RPC thật, pause ball, takeover/spent damage.
- Cloud và build bản giao: kết quả sẽ ghi sau khi chạy xong; không suy từ fixture offline.

Bằng chứng offline: `Logs/M1-checks.log`. Source kiểm tra: `Assets/Editor/M1RegressionChecks.cs`, `M1NetworkChecks.cs`; chạy batch qua `DodgeDislodge.Editor.M1ProjectTools.RunOfflineChecks`.

## Checklist cần người dùng thử giao diện Editor + Windows

1. Hai profile khác Auth: tạo/vào; TEST Playing. WASD riêng từng capsule, slot màu/ID không đổi; camera cả hai phía cùng trục. Lặp đảo creator/guest.
2. Walk thẳng/chéo, sprint3s cạn; nhả rồi chờ1s+6s hồi đầy; Shift đứng yên không tiêu. Crouch2,2, mesh/collider .8 chân không đổi; thả Ctrl đứng1,8. Đối chiếu remote.
3. Space apex1,4/1s, giữ không lặp, nhấn lại trên không không nhảy kép. Alt .15s/2,5m; Alt không WASD theo aim, có WASD theo movement, dash3s cooldown; giữ không lặp; không dash từ không trung. Thử sát cả bốn biên/vạch, với cả hai slot.
4. Ném idle/walk/crouch, sprint/jump/dash bị từ chối cả local và remote. Click UI/ra sân không đổi aim hoặc bắn; không có late throw sau menu/pause. L/R,V,R vẫn hoạt động trong trạng thái hợp lệ.
5. 12/22, hai chiều: đứng trúng bổng/sệt đúng1HP, crouch né bổng ở đoạn còn cao nhưng vẫn bị sệt; jump né sệt nhưng có thể trúng bổng. Target di chuyển/cắt ngang/dash vẫn hit theo geometry, không invulnerability. Ghi shot/HP/authority/RTT/request echo; tách mesh trễ với sai hit.
6. TEST ngắt NGO + retry6s **giữa jump**, **giữa dash**, và stamina chưa đầy/cooldown chưa hết: lặp guest và authority. So frozen motion, feet/velocity/height, progress, stamina/wait/cooldown. Gameplay/ball/timer dừng trong pause+3s; nhận lại đúng collider/Auth/slot; resume phần còn lại, đúng2capsule/1MatchState/1bóng.
7. Ngắt lại trong countdown: deadline/epoch hợp lệ, input/ACK/countdown cũ không mở gameplay. Hủy recovery rồi phòng mới: default HP/stamina/cooldown, không motion/bóng/debug/recovery cũ. TEST20s timeout/Leave forfeit cả hai chiều; MatchEnd không di chuyển/ném.
8. Mở Esc trong Playing không pause toàn trận. Keep Playing đóng; mở/đóng bằng Esc rồi WASD/Space/Alt lại bình thường; click menu không ném. Alt có thể bị Windows dùng khi chuyển ứng dụng: cần nhấn khi Game view/game có focus.
9. Resize16:9,4:3 và cửa sổ hẹp, capsule jump và đường bóng không ra khung; thu debug, markeraim không giật khi qua UI. Thử nền khi đổi cửa sổ, gameplay clock không dừng.
10. Regression phòng: Waiting creator Leave đóng, guest về menu; guest leave/rejoin đúngIDslot, room mới không giữ state, mã đóng/phòng đầy bị từ chối rồi dùng mã mới được. Regression bóng tường→hit, sàn>8/≤8, spent không hồi sinh, pause/takeover sau wall/floor giữ bóng.
11. Thử riêng hai máy/hai mạng, mất mạng thật/jitter/loss và kill tiến trình. TEST shutdown **không chứng minh** các ca này; ghi log/timeline trước đánh dấu đạt.

Chưa triển khai nhặt/tích lực/giữ/thu hồi M2, utilities, shrink, ragdoll, animation/art hoặc luật vòng đấu đầy đủ.

## Cloud thật đã chạy (10/10/2026)

Editor batch + Windows headless cùng máy, profile `m1_probe_editor_1010` / `m1_probe_windows_1010`, Authentication ID khác nhau, phòng trên Cloud production hiện có. Error Pause bật trong Editor probe. Không injected latency/loss. Probe chỉ nằm trong project cô lập, **đã loại khỏi Assets và build bản giao**; thay input phần cứng bằng owner snapshot/logic movement scripted, không thay SDK/Auth/Lobby/NGO.

Cả hai log có COMPLETE:
- 22m/s: standing high hit đúng1HP; high miss crouch ở đoạn còn cao; low hit crouch; hit Free ball một lần, kiểm tra lặp; shot mới đúng1HP sau takeover.
- Guest gửi RPC sprint/jump/dash và giả Auth/slot đối phương: authority từ chối.
- Guest TEST shutdown + retry6s với jump progress .25s; writer/creator TEST shutdown + retry6s với dash progress .075s. Rejoin thật vào phiên cũ, Auth/slot không đổi; giữ frozen motion, velocity, geometry, stamina/delay/cooldown, HP và cùng bóng Free; collider được khôi phục trước ACK, deadline không kéo dài, countdown3s không tiến trình, resume tiếp tục phần jump/dash/cooldown còn lại; đúng2 capsule/1MatchState.
- Guest takeover sau creator disconnect; ném từ writer mới đạt đúng1HP.

RTT service đo qua transport client0: **47–58ms**. Reader request→snapshot echo đo được **133,6ms** ở shot2 (high miss); writer local echo **0,8–2,1ms** ở các shot được log. Không gọi RTT0 ở lượt probe đầu là độ trễ mạng thực. Những số này chỉ mô tả lượt cùng máy này, không đảm bảo DA đủ cho né/dash dưới jitter/loss.

Lượt probe đầu dừng sau phục hồi/collider/countdown vì JsonUtility bỏ struct snapshot trong file đối chiếu; không coi là recovery PASS. Đã đổi probe sang FastBufferWriter/Reader **serializer NGO thực**, chạy lại từ phòng mới và cả hai COMPLETE. Lượt thứ hai giữ thêm bóng Free qua recovery.

Bằng chứng: `Logs/M1-cloud-editor2.log`, `M1-cloud-windows2.log`, `M1-cloud-evidence.json`, `M1-cloud-probe-source.cs`, `M1-cloud-entry-source.cs`. Log lần đầu được giữ với tên không có hậu tố2. Đây là bằng chứng Cloud network/snapshot/RPC/rejoin scripted; **chưa kiểm tra GUI, thiết bị input, né bằng chuột/WASD, mất mạng thật, kill, hai máy/hai mạng**.

## Bản giao cuối

Build Development Windows x64 thành công, đã đưa **367 file** tới `Builds/M1Windows`. Đối chiếu hash 98 input source/asset/package/config trong `Logs/M1-build-manifest.json`; DLL bản giao không chứa M1CloudProbe. Unity tự serialize thêm các field GraphicsSettings mặc định trong clone; đã so đúng các field thêm, giữ nguyên GraphicsSettings của project gốc. Scene M0d/settings/prefab legacy được giữ.

Kiểm tra cuối phát hiện một race khi shutdown: SpawnManager bị NGO bỏ trước callback despawn, nhưng cache motion còn tick. Đã chặn Update/cache/payload trong giai đoạn shutdown; chạy lại full offline suite **đạt, không lỗi runtime**, log cuối `Logs/M1-checks.log`. Cloud COMPLETE phía trên chạy trước guard cleanup này; không thay luật chuyển động/recovery, kết quả source và timeline được giữ riêng. Log lỗi trước sửa ở `Logs/M1-checks-before-cleanup-fix.log`.

Bản giao headless đã khởi động: không exception C#; có Curl35 “connection reset” từ endpoint chưa xác định (cũng xuất hiện trước Cloud COMPLETE). Không coi startup này là xác nhận render/GUI hay Cloud. Log `Logs/M1-windows-startup.log`. Compile/validate/build ở `Logs/M1-build.log`.

Không Git/commit/push, không nâng package hoặc đổi Cloud/billing. Các phép thử GUI và mất mạng thật/kill/hai máy/hai mạng ở checklist vẫn cần người dùng chạy.


### X?c nh?n GUI c?a ng??i d?ng khi b?t ??u M2

Ng??i d?ng ?? th? Editor + Windows tr?n c?ng m?y v? x?c nh?n movement, crouch/jump/dash, menu/Keep Playing, ch?n n?m sai tr?ng th?i, collider crouch/jump v? reconnect gi? stamina/cooldown ??u ??t. ??y l? ki?m tra th? c?ng c?a ng??i d?ng, t?ch kh?i Cloud scripted/offline n?u tr?n; ch?a x?c nh?n m?t m?ng th?t, kill ho?c hai m?y/hai m?ng.
