# M0b — MatchState đồng bộ và tiếp quản quyền ghi

Ngày kiểm tra: 09/10/2026. Project thực tế: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`; Git root là thư mục cha `dodge-and-dislodge`. Tiếp nối checkpoint M0a `ae4d962` và commit nền `f68576e`. Checkpoint M0b tạo commit cục bộ theo yêu cầu; không nâng package, thay cấu hình Cloud/billing hoặc push.

Unity **6000.6.5f1**, NGO **2.13.3**, Multiplayer Services **2.3.3**. Kết quả online M0a trong [m0a-testing.md](m0a-testing.md) và kết quả online M0b dưới đây đều là **người dùng kiểm tra thủ công**, tách biệt với kiểm tra tự động của Codex.

## Checkpoint M0b — kết quả người dùng kiểm tra thủ công

Người dùng đã chạy **Editor + Windows online trên Unity Cloud, trên cùng một máy**, dùng hai Authentication profile khác nhau và xác nhận các kết quả dưới đây khi chốt checkpoint M0b. Đây là kết quả do người dùng báo lại; Codex không trực tiếp chạy hai tiến trình online. Các kiểm tra tự động/offline được ghi riêng ở mục phía dưới.

| Ca online đã được người dùng xác nhận | Kết quả |
|---|---|
| Đồng bộ slot, HP và revision; chỉ bên có quyền ghi sửa được state | Đạt |
| Đồng bộ phase và đồng hồ; đổi cửa sổ không làm đồng hồ dừng | Đạt |
| TEST disconnect NGO ở cả hai chiều Editor → Windows và Windows → Editor | Đạt: bên còn lại tiếp quản, giữ HP/điểm/hiệp/phase và đồng hồ, tiếp tục cập nhật state được |
| Người vào sau | Đạt: nhận snapshot hiện tại và đồng hồ đang chạy |
| Creator chủ động đóng phòng | Đạt: guest trở về menu |
| Tạo/vào phòng mới không restart | Đạt: không mang state trận cũ sang phòng mới |
| Guest rời/vào lại | Đạt: đúng Authentication ID và slot; trạng thái chủ phòng và đồng hồ không reset |
| Người thứ ba vào khi phòng đủ hai người | Đạt: bị từ chối, không ảnh hưởng hai người đang chơi |
| Mã hết hiệu lực, sau đó thử mã mới | Đạt: mã cũ bị từ chối, vẫn vào được bằng mã mới |

**Chưa kiểm chứng:**

- Hai máy/hai mạng khác nhau.
- Tắt cưỡng bức tiến trình và mất mạng thực tế.
- Reconnect 15 giây **chưa triển khai**.

Nút TEST disconnect NGO là ngắt kết nối có kiểm soát trong khi giữ Lobby; kết quả của nút này không phải bằng chứng cho tắt cưỡng bức tiến trình, mất mạng thực tế, hai máy/hai mạng hoặc reconnect. Các milestone sau M0b vẫn chưa được triển khai/kiểm chứng trong checkpoint này.

## Phạm vi và dữ liệu

- `Assets/M0b/M0bMatchState.prefab` là NetworkObject riêng, được đặt trong scene `Assets/Scenes/M0aNetworkSpike.unity` và đăng ký trong NetworkPrefabs. Không đặt trạng thái trận trên capsule.
- `OwnershipStatus.SessionOwner` (8), `DontDestroyWithOwner = true`: NGO chuyển quyền trên cùng object khi session owner đổi. Không khởi tạo trận trong callback nhận ownership.
- Một `NetworkVariable<M0bMatchSnapshot>` chứa snapshot nguyên khối: Room ID, writer Authentication ID, hai slot (Authentication ID, presence, HP, hiệp thắng), số hiệp, phase, mốc thời gian, thời gian đã tích lũy và revision.
- Slot nhận diện bằng `Session.Players[].Id` / Authentication ID. Tên hiển thị chỉ trang trí; NGO client ID chỉ dùng kiểm tra quyền mạng. Slot 0 là bên trái, slot 1 bên phải. Capsule điều chỉnh nửa sân theo slot đã đồng bộ.
- Hai slot giữ ID và HP/điểm khi người đó vắng mặt. Cùng profile/ID vào lại giữ slot và dữ liệu. Nếu một ID khác vào thay slot trống, chỉ slot của người mới được đặt HP 3, điểm 0; người còn lại và phase/hiệp/đồng hồ giữ nguyên. Đây là chính sách prototype, chưa phải reconnect 15 giây.
- Presence dựa trên roster Lobby. Ngắt riêng NGO có thể vẫn hiển thị người đó còn trong Lobby/2 người đến khi backend cập nhật; chưa có bộ đếm reconnect.
- Everyone đọc, Owner ghi. Mỗi thao tác còn kiểm tra: object đã spawn, session và NGO đã kết nối, object owner là local client, local client đang là NGO session owner và hai ID quyền sở hữu khớp nhau. Guest không thể sửa bằng handler dù bỏ qua trạng thái nút.
- Snapshot đồng bộ trước `OnNetworkSpawn`; component tiếp tục nhận sau khi MPS gắn session. Reader bỏ snapshot revision cũ và snapshot của phòng khác; `OnNetworkDespawn` gỡ sự kiện và xóa view.
- Với cùng Room ID, takeover chỉ đổi writer ID và tăng revision; giữ slot, HP, điểm, hiệp, phase và mốc thời gian. Khi tạo phòng mới, Room ID mới khởi tạo trạng thái mới, kể cả NetworkManager/scene được tái sử dụng.
- Luồng M0a đóng phòng chủ động vẫn dùng Delete và cleanup. Đổi NGO session owner không phải Delete; Lobby creator/host và NGO session owner là hai vai trò khác nhau.

## Đồng hồ và debug

Đồng hồ dùng `NetworkManager.ServerTime.Time` trên timeline dịch vụ DA, lưu `PhaseStartedAt` cùng `RoundSeconds`/`MatchSeconds` đã tích lũy. Thời gian hiệp/trận chỉ chạy trong Playing; đổi phase chốt phần đang chạy. Mỗi peer clamp mẫu clock không giảm. Không dùng thời gian bắt đầu của tiến trình owner mới, không gửi bộ đếm từng frame và không reset clock khi owner đổi. Revision tăng khi dữ liệu/roster/writer đổi, không tăng theo từng tick đồng hồ.

Từ code NGO đã cài: đường `SetSessionOwner` chuyển ownership; time system tiếp tục đồng bộ với endpoint dịch vụ. Đây là căn cứ chọn clock. Người dùng đã xác nhận clock tiếp tục và giữ khi chuyển quyền bằng nút TEST ở cả hai chiều trên Cloud thật, cùng một máy. Chưa đo định lượng độ lệch giữa hai máy/hai mạng. Clock hiển thị có thể lệch vài frame/RTT; không suy ra không có độ lệch từ kết quả thủ công này.

Panel bên phải ghi rõ **EXPERIMENTAL DEBUG / not match rules**, hiển thị slot/ID, presence, HP, điểm, hiệp, phase, thời gian hiệp/trận, phase remaining, revision, writer và object/session owner ID. Chỉ writer được dùng HP ±1, Win ±1, chọn phase, Next round. HP clamp 0–3, điểm 0–3. Preparing/RoundEnd có đồng hồ 3 giây; Playing hiển thị mốc tham chiếu 140 giây từ lịch shrink của thiết kế. Không tự chuyển phase/shrink khi hết giờ.

Next round tăng hiệp tối đa 5, HP về 3, reset thời gian hiệp và vào Preparing; giữ điểm và tổng thời gian trận. Chưa xử lý tự thắng hiệp/trận. Capsule vẫn di chuyển theo M0a kể cả phase debug/HP 0.

Nút **TEST: disconnect my NGO link (keep room)** chỉ dành cho writer khi có hai peer: chỉ shutdown NGO của tiến trình đó, không gọi Leave/Delete Lobby. Dùng để thử owner election trong session còn tồn tại. Tiến trình bị ngắt không tự reconnect; dùng Leave để cleanup. Leave room / thoát bình thường của creator vẫn đóng phòng chủ động.

## Kiểm tra tự động/offline đã chạy

Chạy Unity batch trên bản sao cô lập `F:\Dodge&Dislodge\_M0bValidation`, dùng đúng package/cache đã cài, để không đóng Editor người dùng. Không sign-in, không tạo allocation hay gọi Lobby/Cloud.

| Kiểm tra | Kết quả |
|---|---|
| Runtime/Editor compile và validate scene/prefab/list/ownership/hash | Đạt, Unity batch exit 0 |
| 9 nhóm regression M0a: vòng đời/cleanup/callback cũ, creator Delete, guest Leave, shutdown/restart NGO | Đạt, cả 9 nhóm ở lần cuối |
| Quyền ghi, HP ban đầu, slot theo ID, leave/rejoin và thay người | Đạt ở lần cuối |
| Phase clock, giữ anchor khi takeover, Next round, revision | Đạt ở lần cuối |
| Serialize/deserialize bằng FastBufferWriter/Reader NGO; reader nhận snapshot hiện tại, bỏ revision cũ/phòng khác | Đạt ở lần cuối |
| Hai NetworkManager NGO/UTP thật trong cùng Play Mode, local DA host + metadata Auth/Lobby giả | Đã qua late join, delta, guest không ghi được, chuyển quyền có kiểm soát, giữ object/state/clock, writer mới ghi được |
| Ngắt peer owner thật + mô phỏng thông báo election; reuse manager cho phòng mới | Đạt, election được đưa vào fixture; không phải Cloud tự bầu owner |
| Windows x64 Development build | Đạt, exit 0; 367 file build khớp SHA-256 với bản sao kiểm tra; 27 file source/assets/package khớp project chính |
| Windows headless startup | Engine 6000.6.5f1 chạy 12 giây, không thấy exception C#; có Curl error 35 (connection reset), chưa xác định endpoint. Chưa thử UI/input/rendering/online |

Fixture gọi internal `PromoteSessionOwner` bằng reflection **chỉ trong Assets/Editor**, để đưa thông báo election vào local DA host. API public không được bật trong package này; `DaHostPromoteSessionOwner` tự động bị điều kiện compile `ENABLE_DAHOST_AUTOPROMOTE_SESSION_OWNER`. Local host không giả được bầu owner của Cloud. Sau ngắt peer thật, fixture đợi host thấy disconnect rồi đưa election vào; chỉ chứng minh giữ snapshot và xử lý takeover, không chứng minh Cloud tự bầu owner.

Log cuối: `Logs/M0b-offline-tests.log`, `Logs/M0b-build.log`, `Logs/M0b-windows-offline.log`. Lần import bản sao ở đường dẫn dài gặp Package Manager EPERM, nên dùng bản sao ở đường dẫn ngắn. Các log fixture trước được giữ; predicate late join đã được sửa để chờ cả snapshot và slot guest, còn fixture disconnect đã sửa theo giới hạn local DA host thực tế.

## Chuẩn bị Unity và Windows

1. Mở đúng project ở đường dẫn trên, đợi import/compile; dùng Play Mode Reload Domain + Reload Scene như M0a. Mở `Assets/Scenes/M0aNetworkSpike.unity`. Scene có thêm một root MatchState riêng, không gắn thêm component bằng tay.
2. Menu **Dodge & Dislodge → M0b → Validate state assets** kiểm tra scene/prefab. **Prepare state assets** tạo/đăng ký assets nếu thiếu; giữ sân/player M0a.
3. Menu **Dodge & Dislodge → M0b → Build Windows test** build scene này vào `Builds/M0bWindows/DodgeDislodge.exe`. Dùng Editor hiện tại cùng **build M0b mới**; executable M0a cũ không có MatchState/protocol mới.
4. Editor giữ profile `m0a_editor`; Windows giữ `m0a_windows` để dùng lại hai ID M0a. Xác nhận Authentication ID thực tế khác nhau. Tên hiển thị có thể giống nhau để kiểm tra slot không dựa vào tên.
5. Tại thư mục project, chạy:

```powershell
.\scripts\Run-M0bWindows.ps1 -Profile m0a_windows -DisplayName 'Player B'
```

Nếu PowerShell policy chặn script, chạy executable trực tiếp:

```powershell
& '.\Builds\M0bWindows\DodgeDislodge.exe' '-dd-profile' 'm0a_windows' '-dd-name' 'Player B' '-screen-fullscreen' '0' '-screen-width' '1280' '-screen-height' '800'
```

Không cần cấu hình dịch vụ mới cho M0b; dùng Cloud project/environment M0a đang hoạt động. Không tự bật paid plan.

## A — Snapshot hiện tại, late join và quyền ghi

1. Editor tạo phòng một mình. Slot 0 = Authentication ID Editor, HP 3, điểm 0, round 0, Waiting; slot 1 chưa có ID. Ghi Object ID/revision/writer.
2. Trước khi Windows vào: writer giảm HP slot 0 xuống 1, tăng điểm lên 2, chọn Playing; đợi ít nhất 10 giây.
3. Windows vào bằng mã: thấy HP 1, điểm 2, cùng round/phase và thời gian đã chạy; không khởi tạo lại HP 3/time 0. ID Windows nằm slot 1. So sánh cả hai panel sau khi snapshot ổn định.
4. Chỉ một tiến trình báo WRITE AUTHORITY. Bên đọc không dùng được nút sửa. Writer thay HP/điểm từng slot/chọn phase: hai bên cùng giá trị/revision, thời gian Playing vẫn tiếp tục.
5. Chọn Preparing: phase remaining 3 giây, không tự chuyển Playing. Chọn Playing, sau đó RoundEnd: active time dừng; Next round: HP 3, thời gian hiệp reset, điểm/tổng thời gian trận giữ.

## B — Guest leave/rejoin và slot ổn định

1. Đặt HP guest 1, điểm guest 1; guest Leave, creator còn trong phòng.
2. Guest dùng cùng profile/ID vào lại mã cũ: đúng slot cũ, HP/điểm giữ nguyên, không reset trận/clock; mỗi người chỉ có một capsule và điều khiển capsule mình trên đúng nửa sân.
3. Tùy chọn guest khác (`-Profile m0b_guest_new`): chỉ slot vắng được thay ID và về HP 3/điểm 0. Slot survivor, hiệp/phase/time không đổi.

## C — Tiếp quản trong session còn tồn tại

1. Hai peer ở Playing, có HP/điểm khác mặc định. Ghi mã phòng, Object ID, hai Authentication ID/slot, round, phase, thời gian và revision.
2. Writer bấm **TEST: disconnect my NGO link (keep room)**. Không dùng Leave room hay đóng ứng dụng bình thường của creator cho ca này, vì đó là Delete chủ động.
3. Nếu Cloud giữ session: peer còn lại giữ mã/cùng Object ID, nhận WRITE AUTHORITY và writer ID của mình. HP, điểm, slot, hiệp/phase giữ nguyên; clock tiếp tục, không về 0/nhảy sang uptime tiến trình; revision tăng. Chờ election vài giây theo dịch vụ, không coi việc phải chờ bầu owner là reconnect 15 giây.
4. Owner mới thay HP/điểm/phase được. Tiến trình đã ngắt không còn ghi được, không tự reconnect. Dùng Leave để cleanup tiến trình đó trước thử tiếp.
5. Nếu backend thật xóa session, ghi rõ log/kết quả; không coi đó là chứng minh takeover thành công. Không được báo chủ động đóng phòng chỉ do disconnect/owner đổi.
6. Đảo Windows Create / Editor Join rồi lặp lại. Tùy chọn kill tiến trình để thử mất kết nối đột ngột riêng; chỉ đánh giá takeover nếu session còn tồn tại. Không có pause/reconnect 15 giây trong M0b.

## D — Giữ các ca M0a

1. Create/join, capsule đúng người, di chuyển đồng bộ và giới hạn sân; guest Leave rồi vào lại.
2. Creator Esc → Leave room (close room): guest về Create/Join với **“Chủ phòng đã đóng phòng”**, không còn panel MatchState/room hay capsule mạng.
3. Tạo/vào phòng mới ngay, không restart: MatchState mới HP 3, điểm 0, round 0, Waiting, clock tích lũy 0; không nhận snapshot phòng cũ. Thử ít nhất ba chu kỳ.
4. Mã phòng đã đóng bị từ chối; sau lỗi vẫn vào được mã mới.
5. Người thứ ba (`-Profile m0b_third`) bị từ chối khi đủ 2; hai peer đang chơi vẫn đồng bộ và cập nhật state bình thường.
6. Đảo vai trò creator/guest và lặp lại. Owner election ở C không được thay cho thao tác đóng chủ động ở D.

Các ca online người dùng đã xác nhận được ghi ở mục checkpoint đầu tài liệu. Checklist A–D giữ lại để tái kiểm tra; các bước tùy chọn/mở rộng không được liệt kê là đạt không tự được coi là đã kiểm chứng. Codex chưa trực tiếp chạy online. Khi thử thêm, ghi hai ID/slot, Object ID, revision trước/sau và log Editor/Windows; không ghi access token. Hai máy/hai mạng, tắt cưỡng bức tiến trình, mất mạng thực tế chưa kiểm chứng; reconnect 15 giây chưa triển khai. Chưa triển khai bóng, utilities, ragdoll, shrink hoặc luật trận đầy đủ.

## API đã đối chiếu

- [NGO Distributed Authority chính thức](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/terms-concepts/distributed-authority.html).
- [NGO NetworkTime chính thức](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/networktime-ticks.html).
- Tài liệu chính thức đi kèm package: `Documentation~/basics/networkvariable.md`; code `NetworkObject`, `NetworkVariable`, `NetworkManager.SetSessionOwner`, `NetworkTimeSystem`, `ConnectionApprovedMessage`, `NetworkConnectionManager` trong NGO 2.13.3; MPS 2.3.3 `ISession.Players`/player ID/state và luồng session M0a hiện có.
