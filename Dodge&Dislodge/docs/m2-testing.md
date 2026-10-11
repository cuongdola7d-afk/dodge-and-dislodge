# M2 — hạn nhặt 15 giây và bóng Free không bị người đẩy

Quyết định hiện tại, cập nhật 11/10/2026. Project: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`. Scene: `Assets/Scenes/M2BallLoopPrototype.unity`. Windows: `Builds/M2Windows/DodgeDislodge.exe`. Cả Editor và Windows phải dùng bản mới vì wire snapshot thay đổi. Giữ Unity6000.6.5f1, NGO2.13.3, MPS2.3.3 và cấu hình Cloud hiện tại.

## Chơi thử với một người, một màn hình

1. Dừng Play cũ, đợi compile, mở scene M2 và Play với profile `m0a_editor`.
2. Mở Windows bằng profile khác:

   ```powershell
   & '.\Builds\M2Windows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name PlayerB
   ```

3. Create/join qua UI, authority bấm **Start round (3s prepare)**, chờ Playing. Đọc HUD receiver LEFT/A hoặc RIGHT/B; creator không mặc nhiên có quyền bóng. Hạn nhặt đầu hiệp bắt đầu khi Playing và Free sẵn sàng.
4. Bên nhận có **15 giây gameplay để F** trong1,2m. Nhặt thành công chuyển Held và bắt đầu30 giây chuẩn bị. Không tới gần bóng vẫn tính15; đây là hạn của bên nhận, không phải hạn sau khi bước vào tầm.
5. Giữ/thả trái = sệt, phải = bổng, đầy sau1s, tốc độ12–22m/s. Đầy không tự ném; release một cú. Aim theo chuột lúc thả. **R** hủy tích; menu/mất focus/sprint/jump/dash cũng hủy, không reset30. Đi bộ/crouch được ném. Sau hủy, thả nút rồi nhấn mới. Thả để ném trước khi đổi sang cửa sổ kia.
6. Accepted throw chuyển receiver ngay và kết thúc lượt cũ; người vừa ném không F lại. Bóng còn sát thương tiếp tục vật lý. Khi Free hợp lệ bên nhận, hạn15 bắt đầu; receiver tự tới F, kể cả bóng còn lăn.
7. Panel có thể thu gọn. HUD hiển thị receiver, hạn nhặt hoặc chuẩn bị, rolling/stopped và thời gian chuyển còn lại. Debug có pickup started/running/deadline/remaining, turn/holder/shot/generation/transfers/recalls/reason, HP/hits, vận tốc/floor/damage. TEST là công cụ thử, không phải bằng chứng thao tác chuột thật.
8. M2 chưa có luật kết thúc vòng đấu đầy đủ M4; để tiếp tục kiểm tra khi HP0, writer có TEST restore HP3/3, không reset receiver/deadline.

## Luật, cấu hình và snapshot

- `Assets/M2/BallLoopSettings.asset`: PickupSeconds=15, ControlSeconds=30, PickupRange=1,2m, charge1s, tốc độ12–22m/s, outside1s, RetrievalStopSpeed=0,1m/s, RetrievalWaitSeconds=2s, cảnh báo chuẩn bị10s. Inspector sửa khi Stop Play, tạo phòng mới để chụp cấu hình; takeover dùng cấu hình snapshot của phòng.
- Receiver xác định theo slot Authentication ID; không suy ra từ clientID/tên/vị trí/thrower. Accepted throw hoặc timeout nhặt/chuẩn bị tăng Turn và Transfers đúng một lần; retrieval đổi vị trí không đổi receiver.
- Hạn nhặt bắt đầu khi Playing, bóng Free không damage, nằm trong vùng chơi và nửa sân receiver (center ±1mm thuộc quyền receiver), không chờ chuyển2s. Không cần người chơi đang trong tầm F. Không tính Attack, sai sân hoặc ngoài vùng.
- Một khi đã bắt đầu, hạn dùng deadline gameplay. Bóng lăn hợp lệ/menu/di chuyển/F sai/request lặp không reset. Khi tạm không hợp lệ, giữ remaining và dừng hạn; trở về hợp lệ tiếp tục remaining. Theo dõi đoạn quét và thời điểm qua biên để không tính phần đường đi sai sân hoặc còn Attack.
- F hợp lệ chấm dứt pickup window và mở30. Hết15: reason **PickupExpired**, clear holder/preparation/rest, tăng generation, đổi receiver/Turn/Transfers một lần, safe-point Free không damage; receiver mới bắt đầu15 mới. Request F theo generation/shot cũ bị từ chối; xử lý deadline trước request ở sát hạn.
- Snapshot có `PickupWindowStarted`, `PickupTimerRunning`, `PickupDeadline`, `PickupRemainingSeconds`, `PickupSeconds`; lưu cùng receiver/holder/turn/shot, preparation deadline, ngoài vùng, retrieval waiting/rest-position/deadline, vị trí/vận tốc/floor/damage/HP. Không tái tạo15 từ đầu khi takeover.
- Free ở sân người ném vẫn lăn/nảy đến khi Grounded, sát sàn thực tế, tốc độ≤0,1m/s; dừng ổn định rồi chờ2 giây gameplay liên tục, chuyển cùng receiver. Trong khoảng này pickup không chạy. Free ở sân receiver giữ vật lý, không đợi dừng/2s. Free lăn về sai sân dùng cùng quy tắc dừng+2; nếu pickup đã chạy, giữ phần còn lại qua chuyển.
- Ngoài vùng liên tục1s thu hồi cùng receiver, không chờ dừng2; giữ pickup budget đã sử dụng. Hết chuẩn bị30 chuyển ngay phía đối phương và bắt đầu pickup15 khi sẵn sàng. Không có Free8s.
- Free **không quét hoặc tách va chạm/phản xạ với capsule người chơi**, bao gồm root/controller di chuyển trực tiếp. Render sphere/shadow collider vô hiệu ngay trước Destroy, không Rigidbody. Bóng vẫn mô phỏng gravity/drag/sàn/tường; không đóng băng tại lúc mất damage. Muốn nhận phải F đúng quyền.
- Attack dùng capsule thực của M1, quét liên tục từng đoạn≤1/120s và xử lý phần đường đi còn lại. Bỏ qua thrower. Một hit đúng1HP, phản xạ vận tốc theo normal với restitution0,45 đang có (không thêm lực mục tiêu), tiêu damage rồi tiếp tục rơi/lăn/nảy. Free sau hit đi xuyên capsule; không hit hoặc phản xạ lại.
- Nếu damage đã mất trước thời điểm contact dự kiến, bỏ contact capsule đó; không HP hoặc bật bóng tại contact cũ. Tường giữ damage. Chỉ đã tiếp xúc sàn thực tế và độ lớn vận tốc≤8m/s mới hết damage, hoặc hit hợp lệ. Shot cũ không tự rearm.
- Pause/recovery/countdown dừng physics, drag và mọi timer gameplay, gồm pickup/rest/preparation/outside. Recovery15s realtime và countdown3 vẫn riêng. Authority mới dùng snapshot/time đã giữ.
- RPC vẫn kiểm Room/Auth/slot/client/epoch/generation/shot/sequence. MatchEnd clear hạn/chờ và vô hiệu request; Leave/phòng mới không tái sử dụng tác vụ phòng cũ. Không có tác vụ async riêng cho pickup timeout/chuyển bóng.

## Các ca GUI Editor + Windows cần thử

Thử từng ca, thao tác cửa sổ đang focus; thả trước khi đổi cửa sổ. Lặp cả hai vai trò writer/reader và LEFT/RIGHT. Thu gọn panel để nhìn sân.

### A. Hạn nhặt và timeout

- Đầu hiệp Playing: HUD15 giảm ở cả hai bên. Không F đến0: chuyển receiver đúng một lần, reason PickupExpired, safe-point phía bên mới, hạn15 mới; HP/đồng hồ trận giữ nguyên.
- Ca mới: tới F trước hạn, pickup kết thúc và preparation30 bắt đầu. F sai bên/ngoài1,2m/lặp không reset15. Di chuyển, mở Esc và để bóng lăn không reset.
- Free nằm bên nhận qua8s: không tự dời hoặc đổi bên vì8; đến15 mới timeout theo luật mới.
- F ngay trước0 được nhặt nếu authority nhận trước deadline; sau0 phải từ chối request cũ, không nhận lại quyền đã mất.

### B. Tạm dừng hạn và chuyển đúng phía

- Ném về sân đối phương, receiver đổi ngay; Attack không chạy pickup, khi spent Free hợp lệ mới chạy15. Người cũ F luôn bị từ chối.
- Ở x khoảng−4 hoặc+4, aim song song vạch giữa theo z và ném vào tường trước/sau sân mình: Attack bật/sàn vẫn không chuyển. Spent còn lăn chưa chuyển; dừng≤0,1 rồi chờ đủ2 mới retrieval phía receiver, đúng một lần, bắt đầu15 nếu chưa chạy.
- Khi Free đã ở sân receiver và pickup đang chạy, để nó lăn trở lại sai sân: remaining dừng, chờ lăn/dừng2 rồi retrieval tiếp tục phần còn lại; không cấp lại15.
- TEST outside của writer: thu hồi sau1 gameplay second, giữ receiver và remaining đã dùng, không chờ2. TEST Free current receiver không cấp lại hạn15 đang hoạt động.
- Receiver F khi Free còn lăn hợp lệ: nhận ngay nếu đủ tầm, không buộc chờ dừng hoặc2.

### C. Không đẩy Free và phản ứng hit

- Đi bộ/chạy/crouch/jump/dash xuyên Free đứng yên và Free đang lăn, cả sát tường/góc: không đổi hướng/tốc độ bởi người, không mang/kẹp bóng. Quan sát Free vẫn tự lăn/nảy/giảm tốc.
- Bóng Free sai sân đang chờ2: người ném thử đi/chạy/dash vào bóng; không làm nó chuyển động lại hoặc trì hoãn retrieval, không F lại được.
- Attack12 và22 vào người đứng/crouch/jump/di chuyển, cả hai chiều và low/high: hình học M1 đúng, hit hợp lệ HP−1 và bóng bật/văng có giới hạn, rơi/lăn tiếp. Crouch né high, jump né low nếu hình học không giao.
- Sau hit đi vào bóng nhiều lần: không damage thêm, không đẩy Free. Tường vẫn giữ damage; floor>8 vẫn nguy hiểm, floor≤8 mới spent; slow airborne chưa floor vẫn nguy hiểm.

### D. Chuẩn bị30 và input Editor

- F rồi tích/R/hủy/tích lại, movement/menu/focus cancel không reset30 hoặc tiêu lượt. Khi Held đầy vẫn giữ; release đúng một shot.
- Held/tích đến30: chuyển ngay phía đối phương, clear holder/charge, generation đổi, thả cũ không ném; receiver mới có15, F mới mở30.
- Game view focus, Playing/Held/stance hợp lệ: press đầu sau expand/collapse UI, giữ trọn, release; UI-origin hold kéo ra sân không ném, panel thu gọn không chắn vùng vô hình.
- R/Esc/Inspector/Console/AltTab/sprint/jump/dash hủy theo luật, không ném muộn. Log `[M2 input]` theo transition, không mỗi frame. TEST throw/scripted không xác nhận mouse GUI.

### E. Recovery gần deadline

- Khi pickup còn khoảng4s, mở Esc trước rồi TEST disconnect+auto retry6s, làm riêng guest và writer. Remaining giữ nguyên qua pause/takeover/countdown3; resume tiếp tục phần còn lại, không15 mới; đúng Auth/slot/receiver, không nhân đôi bóng.
- Lặp khi Held chuẩn bị, Attack đã chuyển quyền, và đang chờ chuyển2 còn~1s; giữ đúng timer/vận tốc/floor/damage/HP/receiver/shot. Ngắt lại trong countdown không chạy deadline cũ.
- Cancel/timeout/Leave rồi tạo phòng mới: không mang pickup/holder/charge/receiver cũ; request cũ không hồi sinh trận.
- Giữ create/join2, phòng đầy/code cũ từ chối, creator đóng Waiting→guest menu, Playing Leave xác nhận forfeit. TEST shutdown chưa chứng minh mất mạng thật/kill/hai máy hai mạng.

## Bằng chứng — tách theo loại

Người dùng đã báo GUI Windows nhặt/tích/thả của **luật trước** đạt. M1 GUI Editor+Windows và M0c TEST giao diện đã có xác nhận thủ công lịch sử; không xác nhận tự động luật lượt mới. Lượt sửa input Editor trước đã chạy code/regression/build, chưa chứng minh giữ/thả mouse Editor thật.

Cloud scripted trước đây có evidence `Logs/M2-cloud-*.log`/`M2-cloud-evidence.json`, dùng luật cũ (crossing/Free8). **Không dùng chúng làm bằng chứng luật mới online đã đạt** hoặc làm GUI evidence.

Các bảng dừng+2s và một-cú-ném phía dưới là kết quả lịch sử; không xác nhận hạn nhặt15 hoặc Free không bị đẩy. Kết quả lượt hiện tại ghi riêng ở cuối tài liệu. Offline tests/NGO fixture dùng input/RPC scripted, injected disconnect và election; không phải Cloud reconnect hoặc giữ/thả GUI thật. Không kết luận DA đáp ứng gameplay cạnh tranh; chưa prediction/lag compensation. DA giữ checkpoint đã publish, không bảo đảm frame local chưa flush khi crash. Chưa kiểm chứng mất mạng thật, kill tiến trình, hai máy/hai mạng.

## Kết quả lượt trước — một cú ném, trước quyết định dừng+2s

| Loại | Kết quả |
|---|---|
| Compile Unity6000.6.5f1 + validate assets | PASS; test exit0 |
| Pure regression M2, cả hai chiều | PASS: receiver explicit/center-only, một accepted throw/transfer, reject/replay không tiêu lượt, Attack sai bên không dời, Free đúng bên lăn/chờ không idle8, Free sai bên/ngoài1s về cùng receiver, timeout/release race/idempotence, MatchEnd không mở lượt mới |
| Snapshot/clock/recovery offline | PASS: wire roundtrip đầy đủ và takeover snapshot khi chuẩn bị/bay/Free sau chuyển; preparation remaining từ cùng frozen clock |
| NGO/UTP hai peer loopback | PASS: đúng receiver tại center, spoof reject, một throw/transfer/hit1HP replicated, stale throw/old thrower F bị từ chối, receiver mới F mở30, Free đúng bên chờ hơn8s không dời |
| NGO pause/takeover/restore ACK/countdown | PASS cả3 trạng thái: Held chuẩn bị, Attack sau transfer, spent Free sau transfer; snapshot/deadline/receiver/turn/shot được giữ. Inject callback disconnect và election, transport/membership vẫn fixture; **không phải Cloud reconnect** |
| Input Editor regression scripted | PASS: press đầu sau UI, UI-origin hold, full hold không auto throw, release một lần; R/menu/focus/stance/generation/phòng hủy, focus resync, paused release và panel collapse/bounds. **Không phải giữ/thả GUI thật** |
| M0a/M0b/M0c/M0d/M1 regression | PASS: lifecycle/phòng, snapshot/permissions, pause/deadline/ACK/stale callbacks, physics swept22/wall/floor/damage/hit một lần, movement/collider |
| Windows Development build | PASS; exit0; 367 file giao về `Builds/M2Windows`, mọi hash khớp clone; source đã test khớp project. Packages và ProjectSettings giữ nguyên |
| Windows startup smoke8s, batchmode/nographics | Không exception C# hoặc tự join phòng; có Curl35 “Connection was reset”. Không kiểm tra GUI/render/Cloud |
| Cloud scripted với luật mới | **Chưa chạy**; evidence Cloud luật trước không xác nhận luật mới |
| GUI thật Editor + Windows với luật mới | **Chưa chạy trong lượt này**; cần người dùng làm các nhóm A–E trên bản mới |

Log `Logs/M2-turn-checks.log`, `Logs/M2-turn-build.log`, `Logs/M2-turn-startup.log`; hash/provenance `Logs/M2-turn-evidence.json`. Diff đối chiếu bằng backup local `Logs/M2-turn-diff.txt`; không dùng Git. Log/build/cache là dữ liệu sinh tự động. Không nâng package, sửa Cloud/billing hoặc làm Git.

## Kết quả lượt trước — dừng2, trước hạn nhặt15 và Free pass-through

| Loại | Kết quả lượt sửa này |
|---|---|
| Unity6000.6.5f1 compile + validate assets | PASS, test exit0; đúng scene M2, persistent DA MatchState, config và prefab |
| Pure regression cả hai chiều | PASS: Attack chạm sàn chưa chuyển, spent tiếp tục lăn/nảy, ngưỡng0.1 rồi ngủ/chờ2 liên tục; không chuyển sớm; moving capsule trước deadline hủy chờ; receiver F được khi Free còn lăn; Free lăn trở lại áp dụng cùng quy tắc |
| Snapshot/clock/pause/takeover offline | PASS: wire roundtrip gồm waiting/anchor/deadline/config; pause/countdown giữ bóng và remaining; takeover/restore snapshot tiếp tục phần còn lại; input timestamp chạy trước sim không hoàn tất chờ sớm |
| NGO/UTP hai peer loopback | PASS: replicated partial wait, frozen snapshot trong pause/countdown, đổi writer giữ deadline/remaining, hết phần còn lại chỉ một placement/generation, không đổi receiver/turn/HP; giữ spoof/replay rejection, hit1HP và Free đúng bên hơn8s không dời |
| Recovery NGO fixture | PASS4 handoff: preparing Held, Attack, spent Free và giữa chờ2s. Inject disconnect callback/election, transport/Auth/Lobby là fixture; **không phải reconnect trên Cloud thật** |
| Timeout/preparation/outside/terminal | PASS:30 giây từ F vẫn transfer một lần; outside1 vẫn immediate không chờ dừng, không đổi receiver; charge/R/menu/focus không reset30; old release/request, repeated retrieval, Stop/MatchEnd và fresh round/room không khởi chạy chờ cũ |
| Input/M1/M0a–M0d regression | PASS scripted: UI/focus/hold/release/stance/cancellation/panel collapse; movement/geometry; swept22 wall/floor/hit một lần; lifecycle, snapshot, recovery deadline/ACK/stale callback/forfeit. **Không phải mouse GUI thật** |
| Windows Development build | PASS, exit0;367 file tại `Builds/M2Windows`, mọi hash khớp bản build; source/config/scene đã kiểm tra khớp project hiện tại. Packages/ProjectSettings giữ nguyên |
| Startup smoke8s bản đã bàn giao | Batchmode/nographics, profile riêng, không tạo/join phòng; không exception C#; có Curl35 “Connection was reset”. Không kiểm tra render/GUI/Cloud; chưa xác định endpoint của Curl35 |
| Cloud scripted / GUI Editor + Windows luật dừng+2s | **Chưa chạy trong lượt sửa này**. Các xác nhận GUI/Cloud lịch sử không chứng minh luật mới đã đạt |
| Mất mạng thật / kill / hai máy-hai mạng | **Chưa kiểm chứng**, giữ nguyên giới hạn M0c |

Log: `Logs/M2-rest-checks.log`, `Logs/M2-rest-build.log`, `Logs/M2-rest-startup.log`; hashes/provenance `Logs/M2-rest-evidence.json`, diff đối chiếu backup `Logs/M2-rest-diff.txt`. Source được kiểm tra/build trong clone riêng để không đóng Unity Editor của người dùng;367 file build hoàn chỉnh đã chép về project hiện tại sau khi người dùng đóng Windows cũ.

Điểm nối trình bày sau này: `M2BallRules.RetrievalDestination` tách cách chọn safe point khỏi điều kiện/deadline. `Recalls`, `LastRecallAt`, reason và generation trong snapshot thông báo placement đã hoàn tất; presentation cần scope theo room/round/generation. Hiện vẫn đặt bóng tại safe point ở cuối thời gian chờ; chưa thiết kế hoặc chạy hoạt ảnh chuyển bóng.

GUI cần làm lại nhóm B (dừng+2, đẩy hủy chờ, rolling receiver pickup), C (30/outside1), D (input Editor) và E (guest/writer reconnect giữa chờ, countdown interruption, Leave/phòng mới). Trên một màn hình, thả ném trước khi đổi cửa sổ; mở sẵn Esc sau ném để bấm TEST ngay khi HUD đang chờ. Đây là kiểm tra chức năng thu hồi; chưa kết luận độ trễ/DA đủ cho gameplay cạnh tranh.

## Kết quả thực sự chạy — hạn nhặt15 và Free không bị đẩy (11/10/2026)

| Loại | Kết quả |
|---|---|
| Compile Unity6000.6.5f1 và validate assets | PASS; batch offline exit0; M0a/M0b/M0c/M0d/M1/M2 assets hợp lệ |
| Pure hạn nhặt, cả hai chiều | PASS với mặc định15: đầu hiệp, F trước deadline/đúng deadline, timeout chuyển một lần/new15, request F cũ/lặp bị từ chối, invalid F và lăn không reset, quét qua biên tạm dừng đúng thời điểm, ngoài1 và chuyển dừng2 giữ budget, pause/wire/takeover gần deadline, chuẩn bị30, MatchEnd/phòng mới |
| Pure Free/collider M1 và hit | PASS: cả walk/sprint/crouch/jump/dash, Free đứng/lăn giống snapshot không có mục tiêu; attack low/high hai chiều với đứng/crouch/jump/di chuyển, đúng hình học hit/miss, một HP, phản xạ normal0,45 có giới hạn; Free sau hit không contact người, tiếp tục rơi/chạm sàn/lăn; damage hết trước contact không HP/deflection |
| Hai peer NGO/UTP loopback | PASS: authenticated RPC/receiver, throw/transfer một lần, hit1HP replicated, stale token/sequence, pickup mới mở30; **native M1 root/collider thực di chuyển và overlap sphere Free** mà vị trí/vận tốc bóng vẫn theo drag, render collider tắt ngay. Input và Auth/Lobby là fixture |
| Pause/takeover/ACK/countdown qua NGO offline | PASS5 trạng thái: preparation Held, Attack sau transfer, spent Free, giữa chờ chuyển2, và pickup gần hết hạn. Đổi writer giữ snapshot/remaining, resume rồi chỉ một timeout PickupExpired/new15; duplicate F dùng generation cũ không tác dụng. Ca gần hạn dùng fixture remaining0,7s để bắt race, không phải chờ15 trên Cloud |
| Input Editor scripted | PASS: fresh press sau UI, UI-origin fence, full hold không tự ném, release một lần, R/menu/focus/stance/generation/phòng cancellation, pause release, collapse giải phóng vùng panel. **Chưa thử giữ/thả chuột Editor GUI thật trong lượt này** |
| Regression M0a–M1 và luật lượt/vật lý M2 | PASS: room cleanup/stale callbacks, snapshot/permissions, recovery, movement/geometry, swept22 nhiều bounce/remainder, cutoff floor8, một-hit-only, explicit receiver/one throw/preparation30/outside1/rest2; không Free8 |
| Windows Development build | PASS; final build exit0, 367 file bàn giao đúng hash vào `Builds/M2Windows`; code/scene/prefab/cấu hình gameplay test khớp project thật; 29 file Packages/ProjectSettings project thật giữ hash ban đầu |
| Startup smoke bản đã bàn giao | Chạy8s batchmode/nographics profile `m2_pickup_smoke`, không tạo/join phòng; không exception C#, có Curl35 “Connection was reset”. Đóng riêng PID smoke do tác vụ tạo. Không xác nhận render/GUI/Cloud; endpoint Curl chưa xác định |
| Cloud scripted của luật15/no-push này | **Chưa chạy** |
| GUI Editor + Windows của luật15/no-push này | **Chưa chạy**; lịch sử GUI Windows và M0c TEST không thay cho các ca mới |
| Mất mạng thật/kill/hai máy hai mạng | **Chưa kiểm chứng** |

Log: `Logs/M2-pickup-checks.log`, `M2-pickup-build.log`, `M2-pickup-startup.log`. Evidence/hash: `Logs/M2-pickup-evidence.json`; diff được tạo bằng so sánh file với backup, không dùng Git: `Logs/M2-pickup-diff.txt`.

Bản sao batch được Unity/URP/NGO chuẩn hóa một số asset render/default prefab và cờ dịch vụ Editor lúc import/build; các sai khác tự sinh được ghi riêng trong evidence, không chép về project thật. Dịch vụ/account/billing không được sửa. Build lấy scene M2 rõ ràng, cấu hình Cloud project và package giữ nguyên; không đưa kết quả offline thành online.

Ưu tiên GUI một màn hình: A (15→đổi phía, F→30, F sai/menu không reset), C (Free không đẩy trong mọi động tác và Attack bật1HP), B (rolling/dừng2/outside1 giữ budget), E (guest/writer TEST recovery gần hết15 và giữa chờ2), D (mouse Editor sau UI). Thả ném trước khi đổi cửa sổ; mở Esc sẵn để bấm TEST đúng mốc cần thử. Chưa thêm hoạt ảnh chuyển bóng.

## Checkpoint thủ công do người dùng xác nhận trước M3 (11/10/2026)

Người dùng đã thử GUI và báo đạt: một cú ném mỗi lượt, chuẩn bị30, hạn nhặt15, bóng sai sân dừng rồi chờ2 trước chuyển, không đẩy Free, hit vẫn bật/văng và đúng1HP. Đây là kết quả người dùng, tách khỏi các kiểm tra offline ở bảng trên; không tự mở rộng thành M3 online đạt, input Editor mới đạt hoặc mất mạng thật/kill/hai máy hai mạng đã đạt.
