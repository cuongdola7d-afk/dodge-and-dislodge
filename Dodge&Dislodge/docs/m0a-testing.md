# M0a — triển khai và kiểm tra

Project thực tế cho lần sửa này: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`. Bản cũ tại `F:\UNITY PROẸCT\Dodge&Dislodge` không được sửa hoặc build trong lần sửa lỗi đóng phòng này.

Phạm vi: scene sân 20 × 12 m, hai capsule, anonymous Authentication, tên hiển thị, phòng riêng tối đa hai người, tạo/vào bằng mã/rời phòng và WASD đồng bộ bằng NGO + MPS + Distributed Authority (DA). Hai capsule trong scene khi chưa kết nối chỉ là preview; khi vào mạng, preview được ẩn và NGO tự spawn một player prefab cho mỗi client.

Chưa có bóng, utility, ragdoll, HP/trận, ready, sprint/crouch/jump/dash, snapshot hoặc reconnect. M0a chưa đồng nghĩa M0 hoàn thành; M0b–M0d còn phải kiểm chứng.

## Phiên bản đã đọc

| Thành phần | Project hiện tại |
|---|---|
| Unity | 6000.6.5f1 (3ff58d469c8a) |
| NGO | 2.13.3 |
| Multiplayer Services | 2.3.3 |
| Authentication (dependency MPS) | 3.8.0 |
| Services Core | 1.18.0 |
| Input System | 1.20.0; Active Input Handling = Input System |
| Unity Transport | 6.6.0, builtin theo lock |

Không cần cài thêm Lobby/Relay SDK riêng, Building Blocks hoặc Multiplayer Play Mode cho phép thử Editor + Windows này. Manifest và lock của project được giữ nguyên. Đã đọc `docs/game-design.md`, code hiện tại và API trong `Library/PackageCache`; không tìm thấy `AGENTS.md` hay hướng dẫn repo bổ sung. Git root của checkpoint là repository cha; Unity project là thư mục con.

## Checkpoint M0a — người dùng kiểm tra thủ công

**Chốt M0a: đạt phạm vi prototype phòng riêng.** Người dùng đã chạy online Editor + bản Windows và trực tiếp xác nhận các kết quả dưới đây. Đây là kết quả kiểm tra thủ công do người dùng cung cấp; Codex không tự chạy hoặc quan sát hai tiến trình online. Các kiểm tra tự động/offline ở phần sửa lỗi đóng phòng được ghi riêng.

| Ca online Editor + Windows | Kết quả người dùng xác nhận |
|---|---|
| Ownership, đồng bộ chuyển động, giới hạn sân | Đạt: mỗi người điều khiển đúng nhân vật; di chuyển đồng bộ và bị giới hạn trong sân |
| Guest rời/vào lại | Đạt |
| Creator chủ động đóng phòng | Đạt: guest tự trở về menu |
| Tạo/vào phòng mới sau khi đóng | Đạt: không cần restart Editor hoặc Windows |
| Đảo vai trò creator/guest | Đạt |
| Mã phòng đã đóng, sau đó mã mới | Đạt: mã cũ bị từ chối; vẫn vào được bằng mã mới |
| Người thứ ba vào phòng đủ 2 người | Đạt: bị từ chối; hai người đang chơi tiếp tục hoạt động bình thường |

**Giới hạn checkpoint:** chưa kiểm chứng hai máy/hai mạng khác nhau, chất lượng với độ trễ/mất gói Internet, reconnect 15 giây hoặc bảo toàn slot/snapshot/HP. Không coi cơ chế DA tự đổi owner là bằng chứng reconnect. M0b–M0d và các milestone sau M0a vẫn chưa hoàn thành; bóng, utilities, ragdoll và gameplay sau M0a chưa nằm trong checkpoint này. Các ca UI, trùng tên, so sánh hai Authentication ID và late join chi tiết chưa được người dùng xác nhận riêng thì vẫn để chưa kiểm chứng trong bảng bên dưới.

## Git và phạm vi checkpoint

Git root dùng cho checkpoint là `F:\Dodge&Dislodge\dodge-and-dislodge`; Unity project nằm tại `Dodge&Dislodge/`. Đã thêm `.gitignore` tại gốc Unity project để các rule cho Library, Temp, Obj, Logs, Builds, UserSettings và file IDE áp dụng đúng cho project con. Một repository Git lồng chưa có commit được giữ lại nguyên dữ liệu dưới `.git-m0a-backup/`, thuộc ignore; các lệnh Git trong project hiện dùng repository cha.

Commit gồm code/tests và scene/prefab/materials M0a kèm `.meta`, cấu hình Unity/Packages, URP/Input cần chạy M0a, tài liệu thiết kế/kiểm tra và launcher Windows. Những thử nghiệm cục bộ SampleScene, Cube, SetupCheck, TutorialInfo và asset DefaultNetworkPrefabs không thuộc scene M0a được giữ ngoài checkpoint. SampleScene vẫn có tên trong danh sách build cục bộ hiện tại; để build checkpoint dùng menu **M0a → Build Windows test**, chỉ chọn scene M0a.

Không đưa build, log, cache Unity, token hoặc thông tin xác thực vào commit. Cloud Project ID trong cấu hình là định danh project, không phải secret. Đây là commit cục bộ; không push.

## Sửa lỗi đóng phòng — kiểm tra ngày 09/10/2026

Nguyên nhân đã đối chiếu với code MPS 2.3.3 đang cài: `SessionHandler.OnDeleted()` chỉ phát event `Deleted`, không cập nhật `State`/`IsMember`. Luồng cũ nhận event rồi gọi `LeaveAsync()` dựa vào trạng thái cache. SDK chạy `RemovePlayerAsync()` vào lobby đã xóa và ném `SessionNotFound`; phần gỡ event, xóa tham chiếu session và reset UI nằm sau await nên không chạy. Log của project này có đúng lỗi `SessionNotFound: lobby not found`.

Thay đổi:

- `M0aRoomLifetime` giữ context riêng cho mỗi phòng. Khi nhận `Deleted` hoặc trạng thái `Deleted`, ẩn session/mã/roster ngay, chặn input và dọn mạng; không gửi thêm Leave/Delete vào backend đã mất. UI hiển thị **“Chủ phòng đã đóng phòng”**.
- Tạo task cleanup trước mọi await, các lần gọi đồng thời dùng chung task. Gỡ đủ năm event khi bắt đầu; callback đã được queue cũng kiểm tra context nên không sửa được phòng mới. Destroy dùng chung cleanup và không cập nhật UI đã hủy.
- Cleanup mạng nằm trong `finally` cả khi backend lỗi. Adapter giữ network handler của phòng cũ, gọi MPS Stop trước, fallback NGO Shutdown khi cần và chờ shutdown hoàn tất để NGO despawn player objects. Nếu shutdown chưa xong, Create/Join vẫn bị chặn bởi trạng thái NetworkManager.
- Creator còn quyền host chủ động rời sẽ Delete; guest chỉ Leave kể cả khi được bầu làm host. Đổi session owner hoặc mất kết nối riêng lẻ chỉ báo trạng thái, không coi là đóng phòng. Creator đã mất quyền host sẽ thấy nút Leave thông thường; không tự xóa phòng của owner mới.
- Mỗi lần Create/Join dùng `SessionOptions.Type` riêng. Đây là khóa registry cục bộ của SDK, không phải mã/ID phòng chung; tránh entry còn sót sau 404 và callback SDK cũ xóa entry của lần vào mới.
- `SessionNotFound` không kèm tín hiệu Deleted vẫn cleanup, nhưng báo phòng không còn tồn tại, không suy diễn là thao tác đóng chủ động. Không thêm reconnect 15 giây, không thay package/plan/billing.

| Kiểm tra của bản sửa | Kết quả thực sự |
|---|---|
| Unity runtime + Editor compile, validate scene/prefab | Đạt trên 6000.6.5f1, NGO 2.13.3, MPS 2.3.3 |
| Editor Play offline | Đạt; scene, hai preview, camera, biên, profile, không sign-in/tạo session |
| 8 nhóm regression vòng đời bằng session giả | Đạt: Deleted với cache Connected/IsMember; callback lặp và cleanup đồng thời; callback phòng cũ; creator Delete; guest Leave/guest thay thế; disconnect/election; 404/lỗi backend-network; close đua Leave; Destroy trong cleanup |
| NGO/UTP thực tế offline | Đạt: spawn object từ capsule prefab, shutdown qua nhánh SDK stop lỗi, xóa player object và restart NetworkManager hai chu kỳ. Fixture bỏ component gameplay DA, dùng host loopback; không kiểm chứng DA online |
| Windows x64 Development build mới | Đạt, exit 0; executable mới tại `Builds/M0aWindows/DodgeDislodge.exe`, hash tất cả file build trùng bản sao kiểm tra |
| Windows headless startup của build mới | Engine 6000.6.5f1 khởi động; không thấy exception C# trong 12 giây. Chưa thử UI/input/rendering hay online. Có `Curl error 35: Recv failure: Connection was reset`, chưa xác định endpoint |
| Source/assets/packages của bản kiểm tra so với project chính | Hash trùng ở 15 file: runtime/Editor scripts, scene, prefab/list, manifest/lock và ProjectVersion |
| Editor + Windows online, hai Authentication profile | Đạt các ca checkpoint theo xác nhận kiểm tra thủ công của người dùng; Codex không chạy online |

Unity batch chạy trên bản sao `Temp/M0aValidationProject` để giữ Editor đang mở. Log kết quả cuối: `Logs/M0a-room-close-tests.log` (exit 0); build: `Logs/M0a-room-close-build.log` (exit 0); Windows startup: `Logs/M0a-room-close-windows-offline.log`. Lần kiểm tra đầu có fixture object tạo runtime thiếu prefab hash, đã sửa sang prefab project; log giữ tại `Logs/M0a-room-close-tests-attempt1.log`. Các warning “expected offline SDK stop failure” trong phép thử cuối được chủ động tạo để kiểm tra nhánh fallback, không phải lỗi dịch vụ online. Không gọi Authentication, Lobby hoặc tạo allocation trong các phép thử tự động.

## Kiểm tra lại lỗi bằng Editor + Windows

Sau khi Unity import/compile xong, mở scene M0a trong **project ở đường dẫn mới** và dùng executable mới tại `Builds/M0aWindows/DodgeDislodge.exe`.

1. Editor dùng `m0a_editor`, Windows dùng `m0a_windows`; xác nhận hai Authentication ID khác nhau. Editor Create, Windows Join và chờ cả hai hiển thị 2/2.
2. Editor Esc → **Leave room (close room)**. Windows phải tự trở về màn Create/Join và báo **“Chủ phòng đã đóng phòng”**. Không còn Room code/Players 2/2 hay capsule mạng; hai preview sân có thể hiện lại sau shutdown.
3. Không Stop Play/khởi động lại Windows: tạo phòng mới và vào lại bằng mã mới ngay trong hai tiến trình. Di chuyển hai capsule riêng và xác nhận không nhân đôi. Lặp ít nhất ba chu kỳ đóng/tạo/vào.
4. Trong phòng mới, Windows guest Leave: Editor giữ mã phòng và còn 1/2, capsule guest biến mất, Editor vẫn điều khiển được. Windows vào lại bằng cùng mã: 2/2, chỉ một capsule mỗi người.
5. Đảo vai trò Windows Create, Editor Join; lặp bước đóng phòng và tạo/vào mới.
6. Thử mất mạng ngắn hoặc DA/session owner election riêng: không được hiện thông báo đóng chủ động chỉ vì disconnect/đổi owner. M0a chỉ báo mất kết nối, cho Leave để vào mới; chưa có tự reconnect. Kill/Stop Play không tương đương thao tác Delete chủ động.

Chưa cần cấu hình dịch vụ mới cho bản sửa. Dùng cùng Cloud project/environment hiện có; không bật dịch vụ trả phí. Checklist dịch vụ và launcher/profile bên dưới vẫn áp dụng.

## Dịch vụ cần bạn kiểm tra

1. Trong Unity → Edit → Project Settings → Services, kiểm tra đúng project `Dodge&Dislodge`, Cloud Project ID `9a51200c-7698-4df4-8490-89d3b3e75754`. ID đã có trong project; điều này chưa chứng minh các dịch vụ backend đã được kích hoạt.
2. Mở Unity Cloud Dashboard của chính project đó, chọn environment `production` (mặc định của scene). Kiểm tra Authentication hỗ trợ anonymous sign-in; không cần cấu hình Steam/Google hay đăng nhập tài khoản cho người chơi.
3. Kiểm tra quyền sử dụng Multiplayer/Lobby và Distributed Authority networking của project. MPS Sessions sử dụng Lobby cho phòng và hạ tầng DA/Relay cho kết nối. Nếu Dashboard yêu cầu thiết lập ban đầu hoặc chấp nhận điều khoản, bạn thực hiện trên tài khoản của mình. Nếu màn hình yêu cầu bật paid plan, thẻ thanh toán hoặc overage, dừng lại để xem xét ngân sách; không có thao tác tự bật từ code.
4. Xem usage/giới hạn hiện hành trong Dashboard trước buổi thử. Bấm Create/Join mới gửi yêu cầu dịch vụ; chỉ mở scene/build chưa tạo session, chưa đăng nhập và chưa tạo allocation. Không cần Matchmaker, Cloud Code hoặc dedicated server hosting trong M0a.
5. Mặc định scene tạo allocation ở `asia-southeast1` (Singapore). Có thể sửa `Region` trên component `M0aSessionController` trước Play. Build hỗ trợ `-dd-region`; region dùng khi tạo phòng, người vào dùng metadata của phòng.

Tôi không đăng nhập Dashboard thay bạn, không kiểm tra Dashboard/billing; người dùng đã xác nhận các luồng backend cần cho M0a hoạt động trong buổi thử online và không thay đổi plan/billing. Project liên kết Cloud không tự giải quyết mọi bước cấu hình dịch vụ.

## Mở scene và build

1. Quay lại Unity, đợi import/compile xong. Console phải không có lỗi C#. Trong Edit → Project Settings → Editor, dùng Play Mode với Reload Domain và Reload Scene bật (đã khôi phục full reload trong `EditorSettings.asset` cho M0a; trước đó project tắt cả hai). Kiểm tra lại nếu Editor đang mở chưa nhận thay đổi settings. Điều này cho SDK và singleton bắt đầu/kết thúc sạch qua các lần Play.
2. Mở `Assets/Scenes/M0aNetworkSpike.unity`, hoặc menu **Dodge & Dislodge → M0a → Open test scene**. Không cần gắn component bằng tay. Scene đã có camera cố định, sân, hai preview, NetworkManager, UnityTransport và UI thử.
3. Inspector của `M0a Network & Session`: `Network Topology = Distributed Authority`, player prefab = `Assets/M0a/M0aPlayer.prefab`, auto spawn client-side bật; danh sách network prefabs đã chứa player. MPS tự cấu hình kết nối dịch vụ khi Create/Join. Không bấm StartHost/StartClient riêng.
4. Dùng **Dodge & Dislodge → M0a → Validate test assets** để kiểm tra cấu hình scene/prefab. Nếu assets chưa có, **Generate missing test assets** tạo chúng. Menu này không ghi đè scene đã tồn tại.
5. Dùng **Dodge & Dislodge → M0a → Build Windows test** để tạo Development build Windows x64 tại `Builds/M0aWindows/DodgeDislodge.exe`. Menu chỉ build scene M0a. Scene M0a đã được đặt đầu danh sách global build scenes của project, SampleScene được giữ sau đó; NGO cần scene đang Play có trong scene list khi bật scene management. Nếu active Build Profile có scene list riêng, thêm M0a ở vị trí đầu trong danh sách đó. Cần Windows Build Support của Editor này. Build bằng backend Player Settings hiện tại.
6. Nếu tự build trong File → Build Profiles, chọn Windows x64 và scene list chỉ gồm scene M0a; tránh để SampleScene là scene đầu tiên. Đổi source/assets sau này thì build lại.

## Chạy Editor + Windows với hai ID

1. Editor: mở scene M0a, Play, nhập tên `Player A`. Profile mặc định là **m0a_editor**. Bấm **Create private room (2 players)**. Khi kết nối thành công, xem mã phòng và Authentication ID trên panel.
2. PowerShell tại thư mục gốc project:

   ```powershell
   .\scripts\Run-M0aWindows.ps1 -Profile m0a_windows -DisplayName 'Player B'
   ```

   Nếu máy chặn script theo Execution Policy, có thể chạy executable trực tiếp, không cần thay policy:

   ```powershell
   & '.\Builds\M0aWindows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name 'Player B' -screen-fullscreen 0 -screen-width 1280 -screen-height 800
   ```

3. Windows: nhập mã từ Editor và bấm **Join by code**. Profile mặc định của build cũng là `m0a_windows`; không dùng `m0a_editor` cho tiến trình thứ hai.
4. Xác nhận **hai Authentication ID khác nhau**, cùng mã phòng, số người `2/2`. Khác tên hiển thị chưa đủ chứng minh khác ID. Profile là cache định danh SDK, không phải tên nhân vật; không đưa profile của người khác vào để khôi phục phiên.
5. Người tạo ở nửa trái/màu xanh; người vào ở nửa phải/màu cam. Click phần sân để bỏ focus ô nhập, dùng WASD. Chỉ cửa sổ đang được focus nhận input; tiến trình còn lại vẫn nhận/gửi mạng trong nền. Esc mở room controls và dừng nhận input cục bộ; không pause người còn lại.
6. Khách bấm **Leave room**: capsule khách được despawn, người tạo chờ tiếp. Khách có thể vào lại bằng mã như một lượt join mới; đây không phải reconnect/snapshot.
7. Người tạo bấm **Leave room (close room)**: xóa session để đóng phòng theo luồng phòng chờ của thiết kế; khách về menu sau sự kiện đóng phòng. Người dùng đã xác nhận guest về menu qua mạng trong checkpoint M0a. DA vẫn có cơ chế chọn session owner khi mất kết nối; M0a chưa triển khai giữ trận/slot hay phục hồi trong tình huống đó.
8. Bấm Leave trước khi Stop Play hoặc đóng build để chờ cleanup dịch vụ. Đóng build bình thường chờ tác vụ Leave; nếu backend cleanup lỗi, UI báo lỗi nhưng vẫn dọn trạng thái cục bộ. Editor Stop/kill process chỉ cleanup best effort; không dùng làm bằng chứng reconnect hoạt động.

Profile chỉ sửa trên UI trước khi Authentication thành công; đổi profile/environment sau đó cần Stop/Play hoặc mở lại build. Cùng profile sẽ tái sử dụng ID anonymous đã cache. Không xóa PlayerPrefs/token để thử lại thường xuyên. Tên hiển thị được lưu cục bộ theo profile và gửi qua player property + NetworkVariable; hai người được dùng cùng tên.

Tham số bổ sung cho build:

| Tham số | Mặc định | Vai trò |
|---|---|---|
| `-dd-profile` | `m0a_windows` | 1–30 ký tự A–Z/a–z/0–9/`_`/`-`; chọn trước sign-in |
| `-dd-name` | Tên đã lưu theo profile hoặc rỗng | Nhãn tối đa 24 ký tự, không phải ID |
| `-dd-environment` | `production` | Cả hai tiến trình phải cùng Cloud project/environment |
| `-dd-region` | `asia-southeast1` | Region cho người tạo phòng |

## Các ca chạy thực tế — nguồn kết quả là người dùng

“Đạt (người dùng)” chỉ áp dụng cho những hành vi đã được xác nhận trong checkpoint; các dòng chưa xác nhận vẫn cần kiểm tra riêng.

| Ca | Điều kiện / phạm vi đã xác nhận | Kết quả |
|---|---|---|
| Anonymous sign-in / ID | Prototype đã vào phòng online; đối chiếu riêng hai Authentication ID trên UI | Chưa xác nhận riêng việc đối chiếu ID |
| Tạo + vào | Editor và Windows tạo/vào phòng online | Đạt (người dùng) |
| Ownership | Mỗi tiến trình chỉ điều khiển đúng nhân vật của mình | Đạt (người dùng) |
| Đồng bộ di chuyển | Hai tiến trình thấy chuyển động đồng bộ | Đạt (người dùng) |
| Late join chi tiết | Vị trí người tạo trước lúc guest vào được phục hồi đúng, xoay/đứng yên phản chiếu chính xác | Chưa xác nhận riêng |
| Biên sân | Di chuyển bị giới hạn trong sân/nửa sân | Đạt (người dùng) |
| Tốc độ đi chéo | Đi chéo không nhanh hơn đi thẳng | Chưa xác nhận riêng |
| Nhập UI | Gõ tên/mã và mở Esc không làm capsule di chuyển | Chưa xác nhận riêng |
| Mã phòng đã đóng | Mã cũ bị từ chối; nhập mã mới sau đó vẫn vào được | Đạt (người dùng) |
| Mã sai bất kỳ | Báo lỗi, giữ ô mã để sửa, không phát sinh capsule mới | Chưa xác nhận riêng |
| Phòng đầy | Người thứ ba bị từ chối; hai người hiện tại vẫn hoạt động bình thường | Đạt (người dùng) |
| Trùng tên | Hai profile khác nhau cùng tên vẫn có hai ID/capsule và chỉ điều khiển đúng mình | Chưa xác nhận riêng |
| Guest rời/vào lại | Rời và tham gia lại được | Đạt (người dùng) |
| Creator chủ động đóng | Guest tự trở về menu | Đạt (người dùng) |
| Phòng mới sau khi đóng | Tạo/vào được ngay trong hai tiến trình, không restart | Đạt (người dùng) |
| Đảo vai trò | Windows/Editor đổi vai trò creator/guest và hoạt động được | Đạt (người dùng) |
| Hai máy/hai mạng | Đồng bộ hai chiều qua Internet trên hai máy/mạng khác nhau | **Chưa kiểm chứng** |

Mất mạng chủ phòng/khách, 15 giây pause, giữ HP/slot/snapshot và phục hồi sẽ là M0b/M0c. Không tính các ca đó đạt chỉ vì DA tự đổi owner. Phòng đầy cần ID thứ ba, không dùng lại profile của một thành viên đang ở phòng.

Logs: Editor Console có prefix `[M0a]`; launcher Windows ghi `Logs/M0a-Windows-<profile>.log`. Nếu chạy executable trực tiếp không có `-logFile`, xem `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Dodge&Dislodge\Player.log`. Log có profile/PlayerId/clientId/side/topology để đối chiếu; không log access/session token. Khi lỗi ghi nguyên mã `SessionError` và bước thực hiện, tránh đoán mọi lỗi mạng là mã phòng sai.

## Kiến trúc để tiếp tục M0b/M0c

- `M0aRoomLifetime` + `M0aSdkRoomSession`: context/event/task cleanup theo phòng và adapter SDK/NGO; regression runner `M0aRoomRegressionChecks` kiểm tra race và shutdown offline.
- `M0aSessionController`: khởi tạo UGS theo profile/environment, anonymous sign-in, vòng đời session và UI thử; serialize các thao tác async để không tạo hai session khi double-click.
- `M0aCapsule`: owner ghi Authentication ID/tên/nửa sân vào NetworkVariables; input bị chặn nếu không phải player object/owner/đúng ID. NetworkTransform của NGO tự dùng owner authority trong DA. Prefab có ownership `None`, khóa ownership khi spawn và không giữ body khi owner rời.
- `M0aLocalSettings`: tách profile/tên, tham số CLI và clamp biên. Movement chỉ đi bộ 4,5 m/s ở cao độ cố định; chưa là controller vật lý hoàn chỉnh M1.
- `M0aArenaView`: camera nghiêng 60°, giữ toàn sân, dành mép trái cho panel thử.
- `M0aProjectTools` (Editor): tạo assets, kiểm tra cấu hình và build Windows riêng.

M0b nên thêm MatchState riêng do session owner quản lý và stable player slots theo Authentication ID; không đặt HP/inventory lên body. Kiến trúc DA là spike có mức tin cậy client, chưa chứng minh chất lượng bóng nhanh/physics hay chống gian lận.

## Tài liệu chính thức đã đối chiếu

- [MPS: tạo session](https://docs.unity.com/en-us/mps-sdk/create-session): `MaxPlayers` tính cả người tạo, `WithDistributedAuthorityNetwork()` cấu hình kết nối.
- [MPS: xóa session](https://docs.unity.com/en-us/mps-sdk/delete-a-session), [đổi host](https://docs.unity.com/en-us/mps-sdk/session-host-migration).
- [MPS: vào bằng mã](https://docs.unity.com/en-us/mps-sdk/join-session), [rời session](https://docs.unity.com/en-us/mps-sdk/leave-a-session).
- [Authentication: anonymous sign-in](https://docs.unity.com/en-us/authentication/use-anon-sign-in), [profile management](https://docs.unity.com/en-us/authentication/profile-management).
- [NGO 2.13: Distributed Authority](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/terms-concepts/distributed-authority.html), [DA quickstart](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/learn/distributed-authority-quick-start.html).
- [MPS: regions](https://docs.unity.com/en-us/mps-sdk/networking/locations-and-regions), [billing](https://docs.unity.com/en-us/mps-sdk/mps-billing).

Các API cụ thể còn được đọc từ package cache đúng version: `SessionOptionsExtensions`, `SessionHandler`/`ISession`, `NetworkManagerSession`, `PlayerProperty`, `NetworkObject`, `NetworkConfig`, `NetworkTransform`, `NetworkVariableBase`. Không sử dụng API quickstart cũ theo trí nhớ.
