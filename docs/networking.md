# Mạng, session và protocol

Đường dẫn code tính từ `Dodge&Dislodge/Assets/`. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.
Quy trình nâng protocol và cảnh báo công cụ: [../CLAUDE.md](../CLAUDE.md#protocol-mạng).

## Kiến trúc

- **Package:** NGO 2.13.3, Unity Transport 6.6.0, Multiplayer Services 2.3.3. [code: `Packages/packages-lock.json`]
- **Topology:** Distributed Authority (DA) qua Multiplayer Services. `Scripts/M0a/M0aSessionController.cs:340-351` tạo phòng private 2 người bằng `WithDistributedAuthorityNetwork(region)`; người thứ hai vào bằng `JoinSessionByCodeAsync`. [code]
- **Đăng nhập:** profile Authentication lấy từ `-dd-profile`, mặc định `m0a_editor` trong Editor và `m0a_windows` trong Player (`M0aSessionController.cs:218`). Vì vậy Editor + Player cùng máy tự có hai danh tính; hai Player trên cùng máy phải truyền `-dd-profile` khác nhau. [code]
- **Một chủ vòng đời:** scene `M6bFrontend` phải có đúng một `M0aSessionController` (kiểm tra trong `Editor/M6bProjectTools.cs` `Validate`). [code]
- **Phục hồi:** cửa sổ reconnect 15 s, resume 3 s (`M0c/M0cRecoveryRules`; được kiểm bởi `SessionFlowProductionTools.Run`). [code]

## Identity người chơi (`Scripts/M0a/M0aCapsule.cs`)

| Trường | Kiểu | Quyền | Ghi chú |
|---|---|---|---|
| CharacterChoice | byte | owner-write, everyone-read (`:27-28`) | 0 = nam, 1 = nữ |
| OutfitId | FixedString64 | owner-write, everyone-read (`:30-33`) | Chỉ từ outfit đã **Apply** (`SavedOutfit`), kiểm theo catalog theo giới (`:54`) |
| HairId | FixedString64 | owner-write, everyone-read (`:30-33`) | Chỉ từ `SavedHair` đã Apply, kiểm theo catalog (`:55`) |
| AccessoryId | FixedString64 | owner-write, everyone-read (`:35-36`, khai báo **sau** `_hair`) | Từ protocol 5 (2026-11-15). Chỉ từ `SavedAccessory` đã Apply, kiểm theo catalog theo giới (`:56`); property `AccessoryId` (`:47-49`) |

- Ghi khi spawn (`:73`) và khi appearance đã lưu thay đổi (`:95`), cả ba ID trong `SetCharacterChoice` (`:51-58`). Preview/Discard không phát qua mạng. [code]
- ID thiếu/sai/sai giới → Default đúng giới (`M1HairCatalog.ValidId`, `M1OutfitCatalog.ValidId`). Phụ kiện: ID thiếu/sai hoặc không có catalog → `accessory.none` (`M1AccessoryCatalog.ValidId`, `Scripts/M1/M1AccessoryCatalog.cs:14`, catalog được cache). [code]
- Phía hiển thị: `M1CharacterVisual.RequestedHairId` dùng ID mạng khi đã spawn (`Scripts/M1/M1CharacterVisual.cs:67-72`), `RequestedAccessoryId` cũng vậy (`:54-59`); `LateUpdate` áp lại tóc/outfit/phụ kiện mỗi frame (`:169-173`), nên dữ liệu tới sau model vẫn được áp. Ragdoll (`M3ModelVisual`) đọc qua `M1CharacterVisual.Requested*`. Room Lobby đọc cùng ID, kể cả phụ kiện (`Scripts/M6a/M6aRoomPresenter.cs:57`, `Scripts/M6a/M6aFrontend.Lobby.cs:63`). [code]
- Đồng bộ phụ kiện: **đã code, đã biên dịch và qua kiểm tra offline; chưa test runtime/mạng** (xem [CURRENT.md](CURRENT.md#chưa-kiểm-tra)).

## Dữ liệu đồng bộ khác

Struct `INetworkSerializable` (đổi bất kỳ struct nào → nâng protocol):
`M0b/M0bMatchSnapshot`, `M0c/M0cRecoveryRules`, `M0d/M0dBallSnapshot`, `M1/M1CrouchState`, `M1/M1MovementSnapshot`, `M2/M2LoopSnapshot`, `M3/M3Snapshot`, `M4a/M4aSnapshot`, `M4b/M4bSnapshot`, `M4c/M4cSnapshot` (tất cả dưới `Scripts/`). [code]
Manifest build còn ghi `MovementWireSchema=CrouchState` (không tương thích build dùng bool Crouched cũ). [code: `Editor/M6bCurrentBuildTools.cs`]

## Lịch sử ProtocolVersion

| Giá trị | Lý do | Nguồn |
|---|---|---|
| 0 | Scene prototype cũ (M0a…M4c) | [code] |
| 1 | Snapshot ragdoll thay thế snapshot sáu phần | comment trong `Editor/MaleRagdollV2Tools.cs` [code] |
| 2 | Lượt gameplay nữ/ragdoll nữ; scene rollback `Art/Arena/SchoolGym/Revision_v003/M6bFrontend_v002_Rollback.unity` vẫn ở 2 | lý do cụ thể [docs]; giá trị [code] |
| 3 | Thêm OutfitId vào identity (SessionFlow v001, build `SessionFlow_v004`) | [docs] |
| 4 | Thêm HairId (build `HairHud_v001`, build mới nhất hiện có) | `M6b-build.txt` của build đó [code] |
| **5** | Thêm AccessoryId vào identity `M0aCapsule` (2026-11-15) — **hiện hành trong source; chưa có build** | `Editor/M6bProjectTools.cs:23` + `Scenes/M6bFrontend.unity:1443` [code] |

### Nguồn duy nhất (từ 2026-11-14)

- Hằng số `M6bProjectTools.ProtocolVersion` (`const ushort`, `Editor/M6bProjectTools.cs`) là nguồn duy nhất trong code. Các công cụ ghi protocol vào scene (`M6bProjectTools.Prepare`, `SessionFlowProductionTools.Run`, `FemaleGameplayTools.Prepare`, `MaleRagdollV2Tools.Prepare`) và manifest `M6bCurrentBuildTools` đều đọc hằng số này. Trước đó các tool ghi cứng 4, 4, 2, 1 và chuỗi "4". [code]
- Kiểm tra: `scripts/Validate-M6bSource.py` (tĩnh) fail nếu scene `M6bFrontend` hoặc literal protocol nào trong C# khác hằng số; `M6bProjectTools.Validate` (Unity, chạy trước build current saved scene) fail nếu scene khác hằng số. [code]
- Không kiểm tra: các scene prototype (0) và scene rollback (2), vì không được build.
- Quy trình nâng: [../CLAUDE.md](../CLAUDE.md#cách-nâng-an-toàn-không-chạy-prepare).

## SessionFlow v001 (2026-11-13) — tóm tắt

Nguyên văn đầy đủ (mốc UTC, số đo, file bằng chứng): [archive/session-flow-v001.md](archive/session-flow-v001.md). Lưu ý: file đó còn ghi "protocol 3" và "Hair vẫn local" — **đã lỗi thời**, thay bằng bảng trên.

- **Lỗi đã tái hiện:** Match giữ uptime trước khi bind RoomId làm đồng hồ phòng → lease hợp lệ bị coi là stale, mốc Preparing nằm ở tương lai; Windows kẹt Ready ≥ 22 s. [docs]
- **Sửa:** đồng hồ theo phạm vi phòng (`Scripts/M0b/M0bRoomClock.cs`), bind mới mỗi phòng (`M0bMatchState.BindFreshRoomClock`), giữ đơn điệu khi reconnect (`M0cSessionRecovery.Bind`). [code: các hàm tồn tại]
- **Đo được:** Preparing → Playing 2,98–3,02 s, đủ 3–2–1; HUD không hiện sẵn số 3. [docs]
- **Tên trên đầu:** bỏ từ HUD v004 (2026-11-17; `M6bPlayerNameTags.cs` đã xóa, nhãn IMGUI của `M0aCapsule` bị chặn khi có UI trận). Tên người chơi vẫn đồng bộ và hiện ở Room Lobby và màn kết quả. [code]
- **Giới hạn:** Editor + Windows cùng máy, phòng MPS/DA thật; UI scripted; chưa hai máy. [docs]
