# Room, countdown, outfit và tên người chơi — 2026-11-13

## Bản bàn giao và môi trường

- Windows: `Dodge&Dislodge/Builds/M6bWindows_20261113_SessionFlow_v004/DodgeDislodge.exe`. Sao chép **nguyên thư mục**, không chỉ `.exe`.
- Scene `Assets/Scenes/M6bFrontend.unity`, Unity **6000.6.5f1**, Windows x64 Development, D3D11; Editor và Player chạy trên **cùng một máy**, hai tiến trình. Tạo/join phòng thật qua **Unity MPS / Distributed Authority**, không phải fixture transport localhost. Chưa kiểm tra online hai máy.
- Revision nguồn runtime/scene/UI/catalog dùng ở cả Editor và Player: `dacb6d3cb33219fbd6dc23993b18e6dd11175a5e13a13ffd39e70657488cced4`. Đã tính lại sau kiểm tra và khớp. Đây là SHA256 của bộ nguồn được build, không phải commit Git; workspace còn thay đổi chưa commit.
- Protocol **3**, có thêm OutfitId vào player identity. Không trộn với các build cũ protocol 2. Bản trước của người dùng `M6bWindows_20261113_Accessories_v002` được giữ nguyên.
- Tài khoản thử khác nhau: Editor `sessionflow_editor` / `tKJFWvZQhFpv33LRfjz5jxdW9xjq`, tên **EditorAthlete**; Windows `sessionflow_windows` / `6cZSTpZekPUOTgLuKH9no6ruEhEG`, tên **WindowsAthlete**.

Trong thư mục art `Previews/Current/Gameplay/`:

- `SessionFlow_Gameplay.mp4`: 48,97 giây, ghép hai đầu ra Unity thật theo UTC, tốc độ thời gian thực, readback 10 fps; mỗi phía 1280×720. Có tạo phòng, join lần đầu, Ready, countdown, hai nhân vật di chuyển, reconnect và outfit sau khi dựng lại player. Video không phải ảnh AI, không lấy pose từ scene art. Đây là capture camera/UI runtime, không phải bản quay desktop có khung cửa sổ hệ điều hành.
- `SessionFlow_Windows_720p.png`: một frame Windows nguyên kích thước 1280×720, kiểm tra tên và outfit.
- `SessionFlow_v001_Logs.zip`: log Editor/Windows, trace JSONL, mốc UTC và summary của baseline, các lượt kiểm tra thành công và các lượt input chưa đạt. Log giữ từ trước Create/Join đến khi mở input/di chuyển; có log Player đầy đủ và đoạn Editor session. Không kèm command line khởi động Unity Hub.

## 1. Join lần đầu: điều kiện lease dùng sai clock

Nguyên nhân xác nhận nằm ở `M0bMatchState.ClockNow` và thời điểm `M0cSessionRecovery.Bind` khởi tạo clock, **không phải UI bỏ lỡ event**. `M6aFrontend.RefreshLobbyControls` vốn đọc `CanReady` mỗi frame.

Trước sửa, khi cả hai RoomId còn rỗng, phép so sánh `recovery.RoomId == Context.RoomId` vẫn đúng. `Recovery.Now` chưa có anchor của phòng nên chứa uptime tiến trình. `_lastClock = Math.Max(...)` giữ giá trị đó. Khi SDK trả phòng và Recovery bind lại theo thời gian NGO, Match vẫn giữ clock lớn cũ. Lease có pose, client/epoch/slot hợp lệ nhưng bị đánh giá quá hạn theo clock Match.

Baseline `baseline05`, Windows mở trước Editor, phòng `9GKQF7`; mọi thời điểm dưới đây là UTC 2026-11-13:

| Mốc Windows | Join lần đầu | Leave rồi join lại cùng phòng |
|---|---|---|
| Gửi Join | 09:51:29.260 | 09:51:59.208 |
| SDK trả session + thông tin DA | 09:51:33.574 | 09:52:01.135 |
| Transport connected | 09:51:34.865 | 09:52:02.310 |
| NGO connected | 09:51:35.295 | 09:52:02.655 |
| Nhận match và slot hợp lệ | 09:51:35.931 | Trước local-snapshot-ready 09:52:03.471 |
| SDK local-snapshot-ready | 09:51:35.940 | 09:52:03.471 |
| Frontend đã gắn session/Lobby | 09:51:35.981 | 09:52:03.482 |
| Predicate Ready/UI | Vẫn false sau **22,013 s** quan sát | True 09:52:03.617, sau **0,135 s** |

Một sample lỗi: `matchClock=47.654`, clock Recovery `11.559`, lease age theo Match `30.842 s`; `slot=1`, `hasPose`, `motionValid`, `leaseClientMatches` đều true. Lượt vào lại vượt qua vì Recovery đã có anchor; Match object spawn lại xóa `_lastClock`. Không dùng lượt vào lại làm bằng chứng đã sửa first join.

SDK JoinByCode trả session/Lobby và thông tin provision DA cùng một kết quả async; trace ở đây ghi **mốc SDK trả kết quả đó**, không giả lập một timestamp HTTP vào Lobby riêng mà API không cung cấp. Frontend vào Lobby sau bước bind/snapshot; hai mốc này được phân biệt trong log.

**Sửa:** `M0bRoomClock` chỉ giữ giá trị monotonic trong phạm vi RoomId đã bind. Room rỗng không làm bẩn clock; đổi phòng và fresh bind dùng lại anchor của phòng. Không reset clock khi reconnect cùng phòng. `M0cSessionRecovery.Bind` báo fresh anchor cho Match đúng ở nhánh phòng mới. Predicate Ready và các điều kiện đồng bộ gameplay được giữ nguyên.

## 2. Số 3 bị giữ: countdown thật bị đặt vào tương lai

Cùng lỗi clock khiến authority ghi `PhaseStartedAt` ở tương lai so với shared clock. Baseline `baseline01`: phase Preparing thực tế kéo dài **8,457 s Editor / 8,464 s Windows**, PhaseStartedAt đi trước shared clock khoảng **5,431 / 5,340 s**. Đây là phase thực bị giữ, không chỉ chữ HUD đứng sai. Baseline chưa tái hiện được mọi độ trễ “vài chục giây” người dùng thấy, nhưng đã đo được cùng cơ chế và first join bị kẹt ở lượt khác.

Không có tác vụ load scene sân riêng trong các lượt này: sân M6bFrontend đã tồn tại. Thời gian provision/kết nối/snapshot được đo riêng, không tính thành countdown. Ví dụ `verify05`: Editor Create→Lobby **11,265 s**, Windows Join→Lobby **7,210 s**; Windows Lobby→Ready **0,205 s**.

HUD tiếp tục dùng `PhaseStartedAt`/`PhaseRemaining` từ trạng thái bên có quyền ghi trận. Chỉ hiện countdown khi Match/Recovery đã đồng bộ và clock đạt mốc bắt đầu; nếu chưa đạt thì ghi **SYNCHRONIZING COURT**, không treo sẵn số 3. Không có timer local mới.

Ba lượt mở **tiến trình Windows mới + phòng mới** trên chính build v004:

| Lượt | Ready lần đầu Editor/Windows | Preparing→Playing Editor | Windows | Input System tới movement thật |
|---|---|---:|---:|---|
| verify05 | Đạt / Đạt | 3,019 s | 2,980 s | Cả hai di chuyển |
| verify06 | Đạt / Đạt | 2,990 s | 3,006 s | Cả hai di chuyển |
| verify07 — Windows mở trước 20 s | Đạt / Đạt | 2,992 s | 2,992 s | Cả hai di chuyển |

Số đo là thời điểm quan sát snapshot trên từng peer, có sai số theo frame/đường truyền; không phải hai timer độc lập. Có đủ 3–2–1. Trace đôi khi thấy 0 rất ngắn ở cuối Preparing trước gói Playing, không phải countdown kéo dài. Trong `verify05`, input gate mở UTC **14:14:45.495 Editor / 14:14:45.557 Windows**, chênh **63 ms**. Bàn phím thử gửi W 14:14:45.561; movement được quan sát 14:14:45.675 / 14:14:45.644.

**Recovery:** verify05 gọi `BeginRecovery(1)` trên Windows để gây ngắt SDK có kiểm soát, không phải rút cáp. Authority ghi deadline cách clock **14,997 s** ở sample đầu, vẫn là cửa sổ cấu hình **15 s**. Reconnect hoàn tất rồi cùng `ResumeAt=39.0495808616`; countdown resume quan sát **3,007 s Editor / 3,041 s Windows**. Không sửa hằng số 15/3. Player Windows được tạo lại từ NetworkObjectId **20001→30001**, outfit thực vẫn đúng. Verify02 cũng thử recovery thành công trước đó.

## 3. Outfit: trước đây remote bị ép Default theo thiết kế local-only

`M1CharacterVisual.RequestedOutfitId` trước đây gọi `M1OutfitPresentation.RequestedFor(sex, local)`, nhánh remote luôn Default. Không có OutfitId trong player identity; vì vậy không thể suy đồ của đối phương từ save trên máy đang xem.

**Sửa:** thêm `NetworkVariable<FixedString64Bytes>` OutfitId tại `M0aCapsule`, quyền ghi **Owner**, quyền đọc Everyone, cùng cơ chế hiện có của sex/name/auth. Owner đọc **SavedOutfit** của character đã Apply; không đọc draft preview. ID được catalog kiểm tra theo sex trước khi đưa vào FixedString; thiếu, lạ, sai giới hoặc chuỗi quá dài dùng Default đúng giới. Khi save revision thay đổi, owner xuất bản lựa chọn đã Apply.

`M1CharacterVisual`, preview card Room Lobby và đường dựng M3 model dùng identity này. Nhánh ragdoll/recovery hiện có đã gọi `source.RequestedOutfitId`, không tạo hệ visual mới. Spawn mới/reconnect sẽ nhận lại identity, không dựa vào prefab đã lưu sẵn một bộ đồ. Hair và Accessories vẫn theo phạm vi local hiện hành, chưa mở rộng đồng bộ trong lượt này.

Kiểm tra cả owner lẫn remote: **Editor Navy Tracksuit / Windows Coral Hoodie**, đúng cả ID và `SkinnedMeshRenderer.sharedMesh` catalog, không có collider áo. Trước Join đã thực hiện thử bộ khác rồi **BACK→Discard**; chỉ bộ đã Apply xuất hiện ở hai máy. Kiểm tra lại sau reconnect/object mới trong verify05 vẫn đạt. Các kiểm tra catalog offline bao gồm Default nam/nữ, ID không hợp lệ, sai giới và oversized ID.

Đã đọc nhánh respawn/body-generation dùng chung và nhánh M3 lấy outfit mới; **chưa quay một vòng chết/respawn do hit trong phòng thật của lượt này**, không gộp kiểm tra reconnect thành kiểm tra toàn bộ respawn/ragdoll.

## 4. Tên trên đầu

Lớp cũ `M0aCapsule.OnGUI` dùng GUI.Label mặc định tại feet+1,5 m, không căn tâm theo mesh. Mới dùng `M6bPlayerNameTags` trong HUD, chữ gần đen **Bold**, viền ngà mảnh 0,35 đơn vị UI; chỉ lấy tên đã đồng bộ. Không thêm “you” vào tên trên đầu.

LateUpdate sau animation/ragdoll: lấy Head của **model thực đang hiển thị**, cache bounds từ vertex gắn Head và tóc/phụ kiện, đặt nhãn trên đỉnh thêm 0,10 m rồi chiếu theo gameplay camera. Không dùng bounds renderer placeholder quá lớn. Nhãn luôn hướng camera, theo chuyển động và đổi body. Label không nhận focus/raycast/input, không làm nút Esc nhận lại phím di chuyển.

Đã xem đầu ra Windows **1280×720**: hai tên đen, căn giữa, nằm trên tóc; Headphones local của Windows không bị chữ đè lên. Clip có cả hai nhân vật di chuyển. Không thay model, rig, weight, collider, hit, vật lý bóng hoặc animation.

## Phạm vi và công cụ kiểm tra

- 14 kiểm tra deterministic clock/catalog/duration PASS; build và các kiểm tra serialization hiện hành PASS. Đây là kiểm tra logic, tách khỏi clip Unity và kiểm tra mesh thật.
- Các thao tác UI Create/Join/Ready/Apply/Discard trong clip là **scripted qua UI runtime**, không phải người dùng bấm tay.
- Ba lượt cuối kiểm tra W bằng **bàn phím ảo Input System trong từng tiến trình**. Không ghi transform/teleport để giả movement và không bỏ qua focus, CanControl, InputBlocked hoặc GameplayAllowed. Device được nhả và tháo sau thử. Đây không phải bằng chứng bàn phím vật lý.
- Đã thử gửi phím hệ điều hành sau khi người dùng cho phép ở verify04: Windows nhận foreground theo công cụ nhưng Unity không ghi nhận movement; giữ log **FAIL** của lượt đó. Không kết luận phím thật đã đạt. Verify01/03 cũng chưa đạt điều kiện input vì focus/automation. First-join/countdown của các lượt đó được ghi riêng, không đổi nhãn cả lượt thành PASS.
- Chưa test online hai máy, mất mạng vật lý, chết/respawn do hit hay mọi tổ hợp giới/outfit trong phòng thật. Recovery đã test bằng ngắt SDK và tái tạo player thật, không phải assertion offline.
- Capture ban đầu có world đen trên cửa sổ bị che và UI tích lũy frame. Đã sửa **riêng recorder**: panel target xóa trong suốt và request render camera URP hiện tại sau render. Không ép pose, cập nhật skeleton hay đổi gameplay để quay được. Clip bàn giao dùng verify05 sau sửa capture; không dùng các frame lỗi của baseline/verify01 làm bằng chứng hình ảnh.

## File triển khai chính

| Phần | File |
|---|---|
| Clock phòng | `Assets/Scripts/M0b/M0bRoomClock.cs`, `M0bMatchState.cs`; `Assets/Scripts/M0c/M0cSessionRecovery.cs` |
| Outfit mạng | `Assets/Scripts/M0a/M0aCapsule.cs`, `Assets/Scripts/M1/M1OutfitCatalog.cs`, `M1CharacterVisual.cs` |
| Lobby appearance | `Assets/Scripts/M6a/M6aRoomPresenter.cs`, `M6aFrontend.Lobby.cs` |
| Countdown/tên | `Assets/Scripts/M6b/M6bMatchUi.cs`, `M6bPlayerNameTags.cs` |
| Protocol/build manifest | `Assets/Scenes/M6bFrontend.unity`, `Assets/Editor/M6bProjectTools.cs`, `M6bCurrentBuildTools.cs` |
| Test opt-in và revision | `Assets/Editor/SessionFlowProductionTools.cs`, `SessionFlowTrialTools.cs`; `Assets/Scripts/M6b/M6bSessionFlowTrial.cs`, `SessionFlowCapture.cs`; `Assets/Resources/SessionFlowRevision.txt` |
| Tổng hợp evidence | `tools/testing/summarize_session_flow.py`, `assemble_session_flow_video.py`, `Invoke-SessionFlowInput.ps1` |

Chạy `.exe` bình thường **không cài probe, không tự Create/Join hay quay clip**. Chỉ bật recorder/probe khi có cờ `-dd-session-trial guest` hoặc marker Editor rõ ràng. Source/asset và các thay đổi đang có trước nhiệm vụ được giữ nguyên.
