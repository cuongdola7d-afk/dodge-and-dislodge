# M0c — Pause, reconnect 15 giây và resume

## Kết quả giao diện do người dùng xác nhận trước M0d (10/10/2026)

Người dùng đã thử Editor + Windows bằng giao diện trên cùng một máy và báo đạt: reconnect bằng nút TEST; ngắt lại trong countdown; hủy recovery rồi vào phòng mới; Leave/forfeit; timeout ở cả hai chiều. Đây là **kiểm tra thủ công do người dùng báo lại**, tách khỏi các fixture offline và các lượt tự động Cloud/headless ở dưới. Các ghi chú “chưa thử UI” trong lịch sử kiểm tra của Codex mô tả lượt chạy tương ứng, không phủ nhận xác nhận mới này.

**Vẫn chưa kiểm chứng:** mất mạng thật, kill tiến trình, hai máy/hai mạng. Nút TEST ngắt NGO không phải bằng chứng cho các ca đó. M0d thêm snapshot bóng nên các ca tích hợp bóng/pause/takeover/reconnect cần thử riêng theo [m0d-testing.md](m0d-testing.md).


Project: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge` (thư mục Unity con của Git root). Nền M0a/M0b: checkpoint M0b `1b8215b`, tiếp nối M0a `ae4d962`/`f68576e`. Unity 6000.6.5f1, NGO 2.13.3, MPS 2.3.3; manifest/lock và Cloud/billing giữ nguyên. Không commit/push trong lần triển khai này.

## Sửa TEST auto-retry 6s lần hai — timeline và timeout

**Bản trước vẫn thất bại theo log và ảnh người dùng.** Editor + Windows cùng room `dDbJvrHmE4NKDkg9CjHFE5` / code `WFJD6R`. Đây là timeline log gốc, không phải kết quả bản sửa mới:

| Bước | Mốc thời gian NGO / bằng chứng |
|---|---|
| Editor bắt đầu disconnect | 35.780; client 1, objects 3, membership true; deadline cục bộ 50.780 (= +15s). Editor.log:10244 |
| NGO shutdown xong | 35.826; listening/connected false, client 0, objects 0; SDK vẫn Connected/Started. :10275 |
| NetworkModule reset, giữ Lobby | 35.828; NetworkState Stopped, membership true. :10402 |
| Windows takeover, phát hiện mất lease | Reconnecting epoch 1 ở 37.603, deadline 52.602, frozen revision 8. Player.log:240. Chênh 1.82s do lease phát hiện mất kết nối; deadline authority = phát hiện +15s |
| Retry/API membership | Sau hold 6s trả member=true, còn 8.73s. Log cũ không ghi mốc bắt đầu request riêng. Editor.log:10460 |
| Session handle API hoàn tất | 42.054; cùng session/lobby ID, retained handle, membership true, NetworkState Stopped. :10605 |
| Transport DA | **Lỗi đầu tiên: Relay allocation maximum connected players limit reached.** :10751. Sau API handle, trước NGO connected |
| Editor bị pause | :10790 ProgressBarPushScope non-main-thread. Stack: Burst Relay log → Console → PlayerLoopController.SetPaused → EditorApplication.Internal_PauseStateChanged. Ảnh có Pause bật; Update/SDK await không tiến tiếp |
| NGO connected, snapshot, slot present/ACK, countdown | **Chưa tới**, không có marker tương ứng; Lobby Connected/2/2 không chứng minh recovery |
| Authoritative timeout | Windows 52.603: Finished/ReconnectTimeout, epoch/deadline vẫn 1/52.602. Player.log:263 |
| Local timeout | Bản cũ phụ thuộc Update; Editor pause nên Restoring kẹt 0s dù realtime tiếp tục |

Trích đoạn đã lọc: `Logs/M0c-handshake-original-timeline.txt`. Log cũ không đủ UTC/mốc API networking hoàn tất nên không bịa thêm bước hoặc timestamp.

SDK ResetAsync xóa DaHandler.m_JoinAllocation; JoinNetworkAsync lại tạo client JoinAllocation khác. UTP shutdown gửi DISCONNECT tới peer; binding Relay cũ chưa hết TTL nên còn chiếm capacity phòng hai người khi retry giây thứ 6. [Unity Relay lifecycle](https://docs.unity.com/en-us/mps-sdk/networking/relay-servers) mô tả TTL mặc định 10s và CLOSE để rời binding. Đã đối chiếu RelayLayer/UnityTransport/DaHandler/NetworkModule của package đang cài.

Thay đổi:
- Tách retry session/membership (bắt đầu sau hold6s) khỏi join transport. Chờ binding cũ yên 10.5s (TTL Relay10s +0.5s dự phòng) trước JoinNetworkAsync, trong deadline15s gốc. Không tạo DA session mới, tăng capacity hoặc nới deadline. Bản sửa không lưu/rebind client allocation cũ.
- Chỉ hoàn tất recovery khi nhận snapshot đúng room/Auth slot, revision đã freeze, pose và ACK authority của epoch hiện tại gắn với NGO client mới. Debug phân biệt roster membership với NGO lease/ACK.
- Guard generation/deadline/terminal tại mỗi await; không chờ networking vô hạn. MatchEnd/timeout retire attempt trước shutdown/Leave; callback muộn không attach hoặc resume trận. Không đoán authoritative winner khi chưa nhận kết quả.
- Watchdog Editor dùng editor update/realtime để hết hạn khi Editor pause. Không tắt Error Pause hoặc tự unpause Editor người dùng. Thoát Restoring, shutdown NGO và bỏ membership cũ; nếu Editor đang pause, resume Editor để player loop hoàn tất cleanup trước khi tạo/vào phòng mới.
- Log thêm UTC, deadline, API started/completed, NGO connected, snapshot revision/epoch, slot/client/ACK; state transition ghi countdown/deadline để đối chiếu hai bên.

Kiểm tra bản sửa lần hai đã chạy:

| Kiểm tra thực tế | Kết quả |
|---|---|
| Compile, validate assets, M0a/M0b/M0c regression | Đạt; log source cuối `Logs/M0c-handshake-final-offline.log`, exit 0 |
| HTTP/NGO callback muộn, deadline không cần player Update, guard idempotent | Đạt offline: callback hoàn tất sau hủy bị từ chối; Restoring kết thúc, handle Connecting được xóa |
| Handshake | Đạt offline: sai slot/client, revision cũ, ACK muộn ở deadline và snapshot Finished không được dùng để phục hồi; pulse/tick không thay terminal result |
| **Editor + Windows, Unity Cloud thật, cùng máy**, profile riêng | Đạt trong harness headless/batch: Windows guest disconnect/retry6s, Editor creator/authority disconnect/retry6s, Editor lặp lại cùng phòng; hai tiến trình exit 0 |
| Snapshot/pose/countdown/clock và takeover trong lượt Cloud | Đạt: giữ Auth/slot, HP/điểm/hiệp/phase/pose, đúng 2 capsule và 1 MatchState; deadline không đổi qua takeover; clock freeze/countdown3s/resume |
| Pause Editor trong recovery | Đạt Cloud: harness pause **Editor clone** sau shutdown; watchdog hết hạn 15s, LocalCancelled=true, IsRecovering=false, ConnectingSession=null; sau unpause clone NGO dọn xong. Windows kết thúc ReconnectTimeout. Game không tự unpause Editor người dùng |
| Build Windows giao | Đạt, `Logs/M0c-handshake-final-build.log`; `Builds/M0cWindows`. Không có harness kiểm tra trong build giao |

Lượt Cloud đạt: room `rk5a7oYswDwCcAdXA9NQ4P`, log `Logs/M0c-handshake-cloud-editor3.log` / `M0c-handshake-cloud-windows3.log`; Error Pause được bật (marker CLOUD EDITOR). Không có Relay maximum-connected, BIND failure hoặc Retry failed trong lượt này. Harness dùng cùng `BeginRecovery(6)` như nút TEST, không giả lập membership/snapshot. UI/render/input chưa được kiểm chứng vì headless. Core source cuối đã chạy lại online: room `8u7b94NtKpNxZXn8zFoeSS`, log `Logs/M0c-handshake-cloud-editor4.log` / `M0c-handshake-cloud-windows4.log`; Editor + Windows đều exit0. Baseline revision/Auth-slot và marker NGO/snapshot/ACK được thực thi trong lượt này. Gate TTL nằm **trước SDK reconnect/join**, áp cả khả năng SDK auto-start mạng, tính từ khi shutdown thực sự hoàn tất và không dịch lại trên retry. Không giữ NativeArray payload Allocator.Temp của SDK qua await. Lost-membership/replacement branch và guard forfeit trước await có regression offline; chưa thử riêng hai nhánh đó trên Cloud.

Timeline phục hồi đạt, NGO time (deadline cục bộ và authority khác nhau do lease phát hiện ~2s; không thay mốc nào để nới cửa sổ):

| Bước | Windows guest mất kết nối | Editor creator mất kết nối |
|---|---|---|
| Bắt đầu / local deadline | 11.372 / 26.371 | 28.772 / 43.771 |
| Peer phát hiện / shared deadline | 13.340 / 28.340 | 30.627 / 45.627 |
| Retry / membership API start-complete | 17.375–17.640 | 34.775–36.523 |
| Session handle API start-complete (sau TTL) | 21.913–21.914 | 39.308–39.309 |
| DA join API bắt đầu | 21.915 | 39.311 |
| Callback NGO connected | 24.107, client3 | 42.206, client4 |
| Snapshot Observe đầu tiên | 24.108, rev8/epoch1 | 42.210, rev11/epoch2 |
| Authority ghi countdown | 24.204; resumeAt27.204 | 42.280; resumeAt45.280 |
| Client Observe ACK đúng slot | 24.232, slot1/ACK1 | 42.336, slot0/ACK2 |
| DA join API complete / attach | 24.655, còn1.72s | 42.703, còn1.07s |
| Gameplay tiếp tục | 27.204 authority | 45.280 authority |

NGO/snapshot/ACK ở bảng lấy từ callback/Observe thật. SDK Task join trả về **sau** ACK/countdown; giữ thứ tự thực đo đó. Các giá trị là timeline NGO đọc tại từng peer (có độ lệch đồng bộ nhỏ); log coordinator còn ghi UTC để đối chiếu. Lượt guest hoàn tất sau13.28s; lượt creator sau13.93s, trước deadline15s. Countdown3s vẫn riêng sau ACK. Backend/mạng chậm hơn có thể hết budget; khi đó kết thúc thay vì nới deadline hoặc hồi sinh trận.

Các lượt chưa đạt không được tính là thành công: harness Editor đầu tiên sai API bật Error Pause (chưa tới SDK recovery); lượt thứ hai thử rebind allocation cũ bị BIND failure và timeout. Phương án rebind đã loại khỏi source/build. Source harness thực sự dùng ở lượt đạt được lưu tại `Logs/M0c-handshake-cloud-probe-source.cs` và `M0c-handshake-cloud-entry-source.cs`; không nằm trong Assets giao.

Cần người dùng thử lại Editor + Windows **có UI**: TEST6s ở cả hai chiều và vài lượt cùng phòng, đảo creator/guest, xác nhận slot/ACK và countdown; ngắt lại trong countdown; Cancel/Leave trong lúc API đang chờ rồi tạo/vào phòng mới; TEST20s và callback sau timeout. Khi Console Error Pause/Editor Pause bật, watchdog phải thoát Restoring ở deadline; resume/Stop Play để Unity hoàn tất networking/import code mới.

**Chưa kiểm chứng bằng lượt này:** hai máy/hai mạng, mất internet thực tế, kill tiến trình, cả hai mất kết nối không còn authority, lost-membership join trên Cloud. TEST không phải bằng chứng mất mạng thật. Nền M0a/M0b đã được người dùng xác nhận trước đây; lượt này không chạy lại toàn bộ ca online M0a/M0b. Không commit/push, thay package hoặc Cloud/billing.


## Sửa reconnect TEST online — 09/10/2026

**Bản M0c ban đầu chưa đạt reconnect online theo báo cáo người dùng.** Người dùng thử Editor + Windows: ngắt NGO bằng TEST khi internet vẫn hoạt động, Windows hết hạn cục bộ, Editor xử ReconnectTimeout. Giữ snapshot/clock không có nghĩa recovery thành công.

### Nguyên nhân và bằng chứng

- Windows Player.log dòng 193 join room `uwWxK3uz7oxMqvzK4MtYnZ`; Editor `Logs/Editor.log` dòng 9704 cùng ID và dòng 9723 tiếp quản revision 8. Session/state phía peer còn lại vẫn tồn tại.
- Windows dòng 212 cảnh báo StopAsync lần hai sau shutdown: handler đã dừng trước đó, NetworkModule.ResetAsync gọi StopAsync thêm lần nữa. Đây chưa phải lỗi khiến reconnect thất bại.
- Windows dòng 281 là lỗi làm request recovery đầu tiên thất bại: Lobby events subscribe → Wire command reply → 23000, trước SetupSessionAsync/khởi động NGO. Dòng 409 trở đi lặp cùng lỗi. Dòng 1346/1536 khi nhập mã lại báo “player is already a member of the lobby”; không có bằng chứng membership đã mất.
- Code cũ chỉ retire NetworkModule, giữ Lobby subscription cũ, rồi gọi ReconnectToSessionAsync tạo LobbyHandler mới mỗi retry. Cleanup handle cũ nằm sau recovery thành công nên không bao giờ chạy. SDK 2.3.3 gán session ID từ Lobby.Id; không có bằng chứng gửi nhầm join code thay ID.
- Wire đang cài kiểm tra AlreadySubscribed trước RetrieveTokenAsync; channel mới chưa có tên nên bỏ sót channel cũ. Sau lấy token, hai subscription cùng channel. Server AlreadySubscribed (105) được SDK ánh xạ thành Unknown/23000 và Lobby bọc thành câu “Ensure a valid Lobby ID”. Regression đã tái hiện logic/mapping bằng lớp SDK thật với dữ liệu giả. **Log online cũ không giữ mã/message server gốc 105; riêng 23000 không chứng minh Lobby ID sai.**

Trích đoạn log gốc đã lọc thông tin xác thực: `Logs/M0c-reconnect-original-excerpts.txt`. Log cũ không ghi đủ các giá trị NetworkManager/session/lobby từng bước; bản sửa thêm log để đo trực tiếp.

### Thay đổi

- GetJoinedSessionIdsAsync xác nhận membership; nếu handle hiện tại vẫn Connected/IsMember/cùng ID, giữ **chính handle/subscription đó**, chỉ reset NGO/NetworkModule rồi join metadata DA đã có. Áp dụng cả guest và Lobby host, không tạo session/allocation DA mới.
- Nếu cần thay handle, cleanup Lobby cũ **trước** API reconnect/join. Cleanup thất bại không được bỏ qua để subscribe tiếp. Membership đã mất vẫn join cùng ID; callback hết generation không được khởi động request mới.
- Sau phục hồi, chuyển **cùng scoped handler** từ predicate retry sang generation phòng đang kết nối. Guard cũ hết hiệu lực ngay khi retry kết thúc, gây rủi ro lần disconnect/Leave tiếp theo.
- Reset module/allocation trước retry networking kế tiếp, không cleanup lại handle vừa tái sử dụng. Gameplay gate trả false an toàn khi MatchState đã despawn trong cleanup.
- Log mới ghi session/lobby ID, membership, Authentication ID, SDK NetworkState, NGO listening/connected/shutdown/client ID/số object, timeline/deadline/generation, snapshot/pose/phase transition. Không log token, network payload, secret hash hoặc allocation key.

### Kiểm tra bản sửa thực sự đã chạy

| Kiểm tra | Kết quả |
|---|---|
| Compile + validate + regression M0a/M0b/M0c | Đạt, Unity batch exit 0; `Logs/M0c-reconnect-offline-tests.log` |
| Lifecycle SessionHandler/LobbyHandler/Wire thật, metadata/events giả | Đạt: giữ handle, unsubscribe trước replacement, lost-membership join, cleanup failure, callback sau hủy, chuyển guard, mapping 23000; không gọi backend |
| Hai Windows headless, **Unity Cloud thật**, cùng máy/profile riêng | Đạt lượt cuối, cả hai exit 0: guest rồi creator/authority gọi BeginRecovery(6) đúng hành động TEST; giữ ID/slot, HP/điểm/hiệp/phase và pose thật, đúng 2 capsule/1 MatchState, giữ deadline qua takeover, ACK/countdown 3 giây và resume |
| Transport trong lượt Cloud đạt | Lần nối đầu mỗi chiều báo Failed to start the network manager; retry sau phục hồi trong hạn gốc, không gia hạn. Cảnh báo vẫn hiện trong log; nguyên nhân transport đầu thất bại chưa xác định |
| Windows build giao | Đạt, exit 0; `Builds/M0cWindows`, log `Logs/M0c-reconnect-build.log`. Harness Cloud chỉ ở clone kiểm tra và đã loại khỏi build giao |
| Startup build đã giao | Headless 12 giây, không exception C# hoặc harness; có Curl 35/connection reset chưa rõ endpoint. Chưa thử UI/render/input |

Lượt Cloud đầu sau sửa subscription đã nhận snapshot/pose/countdown nhưng chưa đạt toàn bộ harness: phép đo clock chưa tính lease phát hiện 2 giây; cleanup sau lỗi lộ null snapshot. Đã sửa gate và phép đo từ mốc phát hiện, chạy lại đạt. Lượt cuối đo chênh trước phát hiện → freeze 1,923 giây (guest), 1,763 giây (creator); clock đứng trong pause/countdown, không cộng toàn bộ thời gian recovery. Không ghi attempt1 là đạt.

Log lượt Cloud đạt: `Logs/M0c-reconnect-cloud-creator.log`, `Logs/M0c-reconnect-cloud-guest.log`; kết quả/marker: `Logs/M0c-reconnect-cloud-result.json`; source harness: `Logs/M0c-cloud-probe-source.cs` (đều ignore). Phòng tạm được creator Delete khi kết thúc; guest thấy cleanup “lobby not found” do thứ tự đóng phòng, không phải recovery thất bại.

**Cần thử lại Editor + Windows có giao diện:** TEST cả hai chiều/nhiều lượt cùng phòng, đổi vai creator/guest, ngắt lại trong countdown, timeout, Leave/cancel recovery rồi vào phòng mới. Lost-membership join chỉ được regression giả lập, chưa thử Cloud thật. Hai máy/hai mạng, mất internet thật, cả hai mất kết nối và kill tiến trình chưa được kiểm chứng bởi lượt headless này. TEST không chứng minh mất mạng thật.

## Bản chơi thử

1. Mở đúng project, đợi import/compile, mở `Assets/Scenes/M0aNetworkSpike.unity`. Giữ Reload Domain + Reload Scene như M0a. MatchState vẫn là object riêng, có thêm `M0cRecoveryState` trên prefab hiện có.
2. Menu **Dodge & Dislodge → M0c → Validate recovery assets**. Nếu cần chuẩn bị lại, dùng **Prepare recovery assets**. Không bấm StartHost/StartClient bằng tay.
3. Build mới: `Builds/M0cWindows/DodgeDislodge.exe`. Menu **M0c → Build Windows test** build scene này. Editor mới phải đi cùng executable M0c mới; build M0a/M0b cũ khác protocol.
4. Editor dùng `m0a_editor`; Windows dùng `m0a_windows`, xác nhận hai Authentication ID khác nhau. Tên hiển thị không dùng định danh.

```powershell
.\scripts\Run-M0cWindows.ps1 -Profile m0a_windows -DisplayName 'Player B'
```

Nếu policy chặn script:

```powershell
& '.\Builds\M0cWindows\DodgeDislodge.exe' '-dd-profile' 'm0a_windows' '-dd-name' 'Player B' '-screen-fullscreen' '0' '-screen-width' '1280' '-screen-height' '800'
```

Đủ hai người, writer dùng panel debug chọn Playing để bắt đầu thử trận. M0c chưa chạy đầy đủ luật trận/sẵn sàng. Đặt HP/điểm khác mặc định và di chuyển/xoay hai capsule trước khi thử. Debug sửa state bị khóa trong pause/countdown/kết quả. Không có bóng, utilities, shrink hoặc ragdoll.

## Cách hoạt động

- `M0cRecoverySnapshot` là NetworkVariable trên cùng NetworkObject SessionOwner + DontDestroyWithOwner của M0b. Lưu hai lease/pose, pause epoch, deadline reconnect, resume timestamp, revision snapshot bị giữ, trạng thái phục hồi và lý do/kết quả cả trận.
- Authentication ID trong slot M0b là định danh. Heartbeat được đối chiếu với Authentication ID trên player object thuộc đúng sender và roster MPS. NGO client ID chỉ ràng buộc kết nối hiện tại. Không dùng tên hiển thị để khôi phục.
- Heartbeat 0,25 giây. Peer được coi là mất kết nối khi lease quá 2 giây hoặc NGO báo disconnect; client đọc coi pulse authority dừng hơn 4 giây là cần phục hồi. Phát hiện mất mạng có độ trễ, không thể biết ngay thời điểm rút cáp. Transport DA và UTP được đặt disconnect timeout 4 giây, connect timeout 1 giây × 2 lần để socket chết không tiếp tục giữ quyền quá cửa sổ reconnect.
- Peer còn lại chặn input và clamp clock hiển thị khi lease hết, kể cả lúc chờ election. Khi phát hiện mất peer trong trận đã bắt đầu, authority đóng băng M0b clock tại mốc phát hiện, input/di chuyển và pose đã nhận gần nhất; phase/HP/điểm/hiệp giữ nguyên. Pose được gửi trong heartbeat, nên có thể lệch tối đa một khoảng gửi + độ trễ so với chuyển động cuối chưa được truyền.
- Deadline là mốc tuyệt đối trên timeline NGO, độc lập với đồng hồ gameplay đã dừng. Coordinator bên ngoài NetworkObject extrapolate timeline bằng realtime khi socket đã ngắt. Owner mới tiếp quản deadline/epoch hiện tại; không cấp lại 15 giây vì đổi owner.
- `M0cGameplayGate`, `M0cRecoveryState.GameplayPaused`, `GameplayDeltaTime`, `PauseChanged` và `IM0cPausable` là hợp đồng chung cho module sau. Capsule dùng gate này. Không đặt Time.timeScale = 0 vì SDK/network/retry vẫn phải chạy. Module vật lý/timer về sau phải sử dụng hợp đồng pause; M0c chưa có các module đó.
- Tự dùng session ID cũ, không yêu cầu nhập mã: GetJoinedSessionIdsAsync → giữ handle/subscription nếu còn Connected/IsMember, chỉ join lại DA network. Nếu phải thay handle, cleanup Lobby cũ trước ReconnectToSessionAsync khi còn membership; JoinSessionByIdAsync khi mất membership. Nếu membership đổi giữa hai request, fallback join cùng ID. Không tạo room/allocation DA mới để giả reconnect.
- Slot đã có ID trong trận được giữ cho ID đó. Một ID khác không được thay thế slot đang reconnect; guest khác có thể bị backend từ chối do đầy hoặc bị từ chối/kick bởi admission của prototype nếu Lobby đã bỏ membership cũ. Admission ở ứng dụng không phải cơ chế chống gian lận phía server.
- Người trở lại nhận MatchState/RecoveryState cũ, khôi phục pose rồi ACK đúng pause epoch và revision MatchState đã đóng băng. Chỉ khi cả hai lease còn sống và ACK đúng epoch mới bắt đầu countdown 3 giây. Gameplay/clock tiếp tục dừng trong countdown.
- Mất kết nối lại trong countdown hủy countdown và ACK cũ, tăng epoch, mở 15 giây cho **lần gián đoạn mới**. Cửa sổ đã mở trong Reconnecting không được gia hạn. Callback/ACK epoch cũ không bật gameplay.
- Hết hạn khi còn một peer phục hồi: authority ghi `ReconnectTimeout`, người còn kết nối thắng **cả trận**, phase MatchEnd; không chỉ cộng một hiệp. Nếu snapshot authority cho thấy cả hai chưa phục hồi, ghi `BothDisconnectedCancelled`, winner = -1.
- Esc chỉ mở menu, không pause cả trận. Rời trận đang bắt đầu/Playing/pause cần xác nhận, ghi `VoluntaryLeave`, rồi Leave membership thay vì creator Delete. Người còn lại xem kết quả. Nếu client đã mất hoàn toàn kết nối, không thể bảo đảm truyền forfeit; log ghi rõ kết quả chưa được authority xác nhận.
- Phòng chờ giữ M0a: creator Leave đóng phòng/guest về menu; guest Leave để creator tiếp tục chờ. Chọn Leave luôn dừng auto-retry trước khi await backend. Cleanup/callback từ handle cũ không điều khiển networking hoặc UI phòng mới.

## SDK 2.3.3 và giới hạn DA

Đã đọc API/code/tài liệu package đang cài. `ISession.ReconnectAsync()` chỉ reconnect Lobby; không đủ để start NGO. `NetworkModule.NetworkHandler` chỉ cho thay handler khi Stopped; không gán trực tiếp lúc Started. Luồng reconnect của SDK cũng bỏ qua network join nếu người trở lại vẫn là Lobby host.

`M0cSdkNetworkBridge` là cầu nối compatibility dùng reflection tới đúng **implementation MPS 2.3.3 đã cài**: `NetworkModule.ResetAsync`, `NetworkMetadata.Deserialize`, `NetworkModule.JoinNetworkAsync` và `SessionHandler.CleanupAsync`. Nó retire networking cũ, join metadata DA đã có cho Lobby host và dọn handle cũ mà không remove membership. Scoped network handler ngăn handle/request hết hạn start/stop kết nối mới. `link.xml` giữ các type này trong Windows; validate kiểm tra phương thức còn tồn tại. Đây là phụ thuộc internal cần kiểm tra lại khi nâng SDK; lần này không sửa/nâng package.

**Khi cả hai mất kết nối, không còn peer authority để thực thi timeout hoặc lưu kết quả.** Dịch vụ DA không được coi là game server chạy luật của project. Client quá hạn báo dừng/hủy cục bộ và kết quả authority chưa có; không giả lập người thắng. Nếu service không còn giữ snapshot/room, reconnect bị hủy thay vì seed MatchState mới. Snapshot/gameplay chỉ phục hồi khi còn state thật từ DA. Cửa sổ/retry nằm trong tiến trình đang chạy; M0c chưa lưu phiên đang đấu để tự phục hồi sau khi khởi động lại app.

Stop Play trong Editor chạy cleanup và kết thúc tiến trình gameplay; không tương đương rút mạng hay taskkill. Tắt cưỡng bức app không chạy xác nhận Leave. Hai ca đó phải thử riêng; nút TEST không chứng minh hành vi mất mạng thật.

## Kiểm tra thực sự đã chạy

| Kiểm tra | Kết quả |
|---|---|
| Unity runtime/Editor compile + validate MatchState/RecoveryState, SDK bridge | Đạt lượt cuối, Unity batch exit 0 |
| 9 nhóm regression M0a + M0b identity/snapshot/late join/quyền ghi/takeover/restart | Đạt lượt cuối |
| M0c core: pause/deadline, giữ deadline qua tick/takeover, ACK cũ, countdown bị ngắt, timeout cả trận, cả hai vắng không ghi thắng | Đạt lượt cuối |
| Serialize RecoverySnapshot bằng NGO; gate input; scoped SDK callback cũ | Đạt lượt cuối |
| Hai peer NGO/UTP thật trên loopback DA host | Đạt: pause hai bên, clock đứng, deadline qua promotion, ACK/countdown/re-interruption/resume, giữ stats/slot, đồng bộ forfeit từ peer không giữ authority, không tua ngược clock khi kết thúc sau resume |
| SDK reconnect/join thật, khôi phục capsule pose trên Unity Cloud | Lượt đầu chưa thử. Bản sửa sau đó đã thử hai Windows headless/Cloud thật, retained membership và pose; xem mục sửa reconnect ở trên. Lost-membership join chưa thử Cloud |
| Windows Development build/headless startup | Đạt: Windows x64 Development build exit 0; startup headless 12 giây không thấy exception C#. Có Curl error 35 (connection reset), chưa xác định endpoint; chưa thử UI/render/input/online |
| Editor + Windows online M0c, hai máy/hai mạng, mất mạng thật | **Chưa kiểm chứng** |

Log: `Logs/M0c-offline-tests.log`, `Logs/M0c-build.log`, `Logs/M0c-windows-offline.log`. Unity batch chạy trên bản sao cô lập ở đường dẫn ngắn, không đóng Editor người dùng, không sign-in/tạo allocation hay gọi backend trong regression. Các kết quả online M0a/M0b trong tài liệu tương ứng là do **người dùng kiểm tra thủ công**, không phải bằng chứng M0c online đạt.

## A — Guest mất kết nối, phục hồi trong hạn

1. Editor Create, Windows Join. Hai ID/slot khác nhau, hai capsule riêng; đặt Playing, HP guest = 1, điểm creator = 2. Ghi vị trí/hướng, hiệp, phase, thời gian, revision.
2. Windows bấm **TEST: disconnect NGO + auto-retry after 6s**. Editor phải pause; cả hai ngừng input/di chuyển và clock gameplay, realtime reconnect vẫn giảm.
3. Windows tự trở lại session ID cũ, không nhập mã; slot/ID/HP/điểm/hiệp/phase và pose được giữ, không thêm capsule/MatchState trùng.
4. Khi cả hai snapshot/pose đã phục hồi, hai bên thấy countdown 3 giây. WASD không chạy trong countdown; clock tiếp tục sau đó, không về 0 và không cộng thời gian pause.
5. Thử lại bằng **ngắt mạng thật của guest**, phục hồi trong cửa sổ; ghi riêng kết quả. Cùng máy muốn cô lập một app cần firewall/network rule do bạn chủ động cấu hình; Codex không tự sửa firewall.

## B — Authority mất kết nối và takeover

1. Lặp A nhưng người giữ quyền bấm nút TEST/ngắt mạng. Người còn lại phải tiếp quản state cũ, cùng deadline; không tăng lại thời gian reconnect lên 15 mỗi lần đổi owner.
2. Người cũ tự reconnect về slot cũ, không lấy lại authority chỉ vì là creator; writer hiện tại tiếp tục ghi. Cả hai ACK snapshot rồi countdown 3 giây.
3. Đảo Windows Create / Editor Join và lặp lại. Thử mất mạng thật riêng ở cả hai chiều, không coi TEST là đã thử rút cáp.

## C — Timeout và cả hai mất kết nối

1. Trong Playing, guest bấm **TEST: disconnect NGO + hold retry 20s (timeout)**. Authority còn lại phải giữ clock/pose rồi đến deadline ghi MatchEnd/ReconnectTimeout, winner là slot còn kết nối. Điểm/HP không reset và không xử thua một hiệp.
2. Lặp khi writer mất kết nối: người còn lại tiếp quản và xử timeout cùng deadline. Client mất kết nối có thể chỉ hiển thị hết hạn cục bộ nếu chưa nhận được kết quả authority; phải đối chiếu log bên còn lại.
3. Ngắt mạng cả hai tiến trình hơn hạn, sau đó mở mạng: không được có người thắng do suy đoán. Nếu không còn snapshot/authority, client báo hủy/dừng cục bộ; nếu state còn thật và một peer phục hồi trước hạn, kiểm tra kết quả theo snapshot/deadline. Không khẳng định kết quả được lưu phía server khi không còn peer.
4. Thử taskkill một peer riêng; thử cả hai bị kill riêng. App đã chết không thể tự retry; việc mở lại app không phải recovery đã triển khai ở M0c.

## D — Ngắt lần nữa trong countdown, callback cũ

1. Tạo phòng mới, Playing; làm guest phục hồi trong hạn đến countdown 3 giây.
2. Trong countdown, ngắt lại peer đó. Countdown phải bị hủy khi phát hiện disconnect/lease hết; gameplay vẫn dừng. Epoch mới có cửa sổ 15 giây cho gián đoạn mới.
3. Phục hồi tiếp: snapshot/pose giữ nguyên, phải ACK epoch mới và đếm lại đủ 3 giây. Countdown/callback cũ không được làm capsule hoặc clock chạy sớm.
4. Trong auto-retry, chọn Cancel recovery/Leave và xác nhận: không auto-rejoin người đã chọn rời. Sau cleanup tạo/vào phòng mới; request/callback từ phòng trước không thay UI/state hoặc ngắt mạng phòng mới.

## E — Chủ động Leave và regression M0a/M0b

1. Phòng chờ Waiting: guest Leave → creator ở lại; creator Leave → guest về menu “Chủ phòng đã đóng phòng”.
2. Playing: Esc mở menu, clock phía còn lại vẫn chạy; không tự pause toàn trận. Leave match yêu cầu xác nhận. Hủy xác nhận tiếp tục chơi; xác nhận → thua cả trận/VoluntaryLeave, không tự reconnect. Creator Leave trong trận không Delete phòng như phòng chờ.
3. Sau kết quả, Leave và tạo/vào phòng mới không restart: state mới HP 3, điểm 0, round 0, Waiting; không mang snapshot/deadline/epoch cũ.
4. Người thứ ba bị từ chối khi đầy; trong reconnect, thử ID khác khi backend đã bỏ membership cũ: không chiếm slot giữ chỗ và không khiến survivor resume.
5. Late join trước khi đủ hai người: nhận state M0b hiện tại. Guest rời/vào phòng chờ; capsule đúng người/biên/sync. Mã phòng chờ đã đóng bị từ chối, rồi vẫn vào được bằng mã mới.

**Editor + Windows có giao diện chưa được Codex chạy.** Hai Windows headless/Cloud thật chỉ chứng minh các ca ghi rõ ở mục sửa reconnect, không thay toàn bộ checklist. Ghi kết quả mỗi ca kèm thời điểm phát hiện, deadline/epoch trước/sau takeover, ID/slot, HP/điểm, frozen/resumed time và số capsule/MatchState. Không ghi access token. Hai máy/hai mạng và milestone gameplay sau vẫn cần thử riêng.

## Nguồn API chính thức

- [Join/reconnect sessions](https://docs.unity.com/en-us/mps-sdk/join-session): reconnect khi còn membership, join lại khi bị remove.
- [Network connection management](https://docs.unity.com/en-us/mps-sdk/manage-session-network-connection).
- Đối chiếu code installed MPS 2.3.3: SessionManager/SessionHandler, NetworkModule, GameObjectsNetcodeNetworkHandler, NetworkManagerSession, DistributedAuthorityTransport; NGO 2.13.3 NetworkVariable/Rpc/ServerTime/SessionOwner. Các cầu nối internal chỉ hỗ trợ implementation đã validate này.
