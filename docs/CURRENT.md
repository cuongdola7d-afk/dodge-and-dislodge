# Dodge & Dislodge — trạng thái hiện hành

Cập nhật: 2026-11-14 (tổ chức lại từ bản 2026-11-13; nguyên văn ở [archive/CURRENT_2026-11-13.md](archive/CURRENT_2026-11-13.md)).
Quy tắc làm việc và protocol: [../CLAUDE.md](../CLAUDE.md). Chi tiết từng phần ở doc chủ đề, link trong bảng.

Ký hiệu: **[code]** đã đối chiếu source/asset ngày 2026-11-14 · **[docs]** chỉ theo ghi chép cũ, chưa đối chiếu lại.

## Build mới nhất

| | |
|---|---|
| Thư mục | `Dodge&Dislodge/Builds/M6bWindows_20261113_HairHud_v001/DodgeDislodge.exe` |
| Loại | Windows x64 Development, Unity 6000.6.5f1, scene `M6bFrontend` |
| Protocol | **4** (thêm HairId). Không ghép với build protocol 3 (`SessionFlow_v004`) hay cũ hơn. |
| Revision nguồn | `7082f4c53fc405f62537c10db6ffe706834ff361511096511c54f0e50daa3f55` [docs] |
| Manifest | `M6b-build.txt` trong thư mục build |
| HEAD lúc tổ chức tài liệu | `9984700e` "fix: sync applied hairstyles and unify HUD typography". **HEAD hiện tại, chưa xác minh trùng build** (build lúc 2026-11-13T15:48Z, commit ngày 2026-11-14). |

Build đối chứng giữ nguyên: `SessionFlow_v004` (protocol 3), `SessionFlow_Baseline_v007`, `Accessories_v002`, `Character_v001`, `MainMenu_v001`, `HUD_v003`, `Crowd_v001`, `GraphicsLowHigh_v001`. Cách build/chạy: [build-and-test.md](build-and-test.md).

## Tính năng hiện hành

| Tính năng | Phiên bản | Mạng | File chính | Chi tiết |
|---|---|---|---|---|
| Session / phòng / countdown | SessionFlow v001 | DA, 2 người, mã phòng | `Scripts/M0a/M0aSessionController.cs`, `Scripts/M0b/M0bRoomClock.cs` | [networking.md](networking.md) |
| Tóc | Hair v002 + sync v001 | **Đồng bộ** (HairId) | `Scripts/M0a/M0aCapsule.cs`, `M1HairCatalog`, `M1CharacterVisual` | [characters.md](characters.md) |
| Outfit | Collection v003, Tracksuit nam v003 | **Đồng bộ** (OutfitId) | `M1OutfitCatalog`, `Resources/OutfitCatalog.asset` | [characters.md](characters.md) |
| Phụ kiện | Accessories v002 | **Local-only** | `M1AccessoryPresentation`, `Resources/AccessoryCatalog.asset` | [characters.md](characters.md) |
| Main menu / Play UI | Play UI v001 | — | `M6a/UI/Play.uss`, `Resources/PlayUI/` | [ui.md](ui.md) |
| Room Lobby | v003 | đọc outfit/tóc qua mạng | `M6aRoomPresenter`, `Editor/RoomLobbyTools.cs` | [ui.md](ui.md) |
| HUD trận | Gym HUD v003 + font Baloo2 v001 | — | `M6b/UI/Match.uxml`, `Match.uss`, `M6bHudPresentation` | [ui.md](ui.md) |
| Di chuyển / nhảy / air control | Smooth Movement v001 + Air control v001 | snapshot | `M1Movement`, `M4c/MovementSettings.asset` | [gameplay.md](gameplay.md) |
| Vật phẩm | Heal v002, Glue v001, Glove/Fireball v003, Pickup FX v001 | snapshot | `M4bPrototype`, `UtilitySettings.asset` | [gameplay.md](gameplay.md) |
| Co sân + nháy đỏ | M4c + Shrink flash v001 | snapshot | `M4cSettings`, `M4c/ShrinkSettings.asset` | [gameplay.md](gameplay.md) |
| Đồ họa Low/High | v001 + lookdev 2026-11-08 | — | `M6bGraphics`, `High_Daylight.asset` | [graphics.md](graphics.md) |
| Khán giả | Crowd v001 (96 ghế) | local animation | `M1Crowd`, `GymCrowdProfile.asset` | [graphics.md](graphics.md) |

## Chưa kiểm tra

- **Online hai máy thật**: chưa chạy trên bất kỳ build M6b nào. Mọi lượt mạng gần đây là Editor + Windows Player **cùng một máy** qua phòng cloud MPS/DA thật. [docs]
- **Thao tác phím/chuột vật lý** trong Player: các lượt gần đây dùng input scripted/Input System ảo. [docs]
- Vòng chết → hồi sinh do bóng va chạm thật trong phòng cloud; ragdoll trong các lượt mạng được kích bằng fixture M3. [docs]
- Ảnh hưởng của `UnityConnectSettings.m_Enabled=1` mà Unity tự bật trong bản sao build. [docs]
- **Phụ kiện: người dùng đã xác nhận lỗi** — đối thủ không thấy phụ kiện. Khớp với code: phụ kiện còn local-only (xem backlog 2). [người dùng + code]
- Polish hình ảnh phụ kiện **chưa được duyệt**: Headphones với tóc Curls; Champion Belt với Navy Tracksuit; Short Cape với tóc dài và Coral Hoodie. [người dùng]
- Mọi tổ hợp tóc × outfit × phụ kiện × động tác về clipping (Hime chỉ mới xem preview xoay). [docs]
- Cảm giác Run v016 / Idle v016 trong gameplay thực: chờ người dùng duyệt. [docs]
- Hiệu năng (chưa có benchmark; số tam giác không phải kết luận hiệu năng). [docs]

## Hình ảnh: chỉ sửa khi được yêu cầu

Camera, màu sân, ánh sáng, vật liệu và model nhân vật **không còn bị tạm hoãn** (quyết định người dùng 2026-11-14), nhưng **chỉ được sửa khi người dùng ra lệnh rõ ràng cho đúng việc đó**. Không tự ý sửa, kể cả khi thấy lỗi: chỉ báo cáo (vị trí, ảnh/số đo, đề xuất).

## Còn thiếu / đang chờ

- **Chưa có âm thanh**: mục còn thiếu, chưa lên kế hoạch.
- **Ảnh/nhân vật preview chưa giống trong trận** (Character/Room Lobby so với gameplay): đang chờ người dùng gửi ảnh so sánh.

## Tạm hoãn (theo quyết định người dùng)

- Lệch hình ảnh từ điểm cầm sang điểm phóng của ThrowFlow: tạm chấp nhận. [docs]
- 2v2 / 3v3: sau khi 1v1 ổn định. [docs]

## Backlog (theo thứ tự)

1. **Sửa công cụ protocol** — phần lớn đã làm 2026-11-14 (commit `b4af1e5d`):
   - ✅ Hằng số chung `M6bProjectTools.ProtocolVersion = 4` (`Editor/M6bProjectTools.cs`). `Prepare`, `SessionFlowProductionTools.Run` (ghi + chuỗi kết quả/log), manifest `M6bCurrentBuildTools`, `FemaleGameplayTools.Prepare` (trước →2) và `MaleRagdollV2Tools.Prepare` (trước →1) đều đọc hằng số này. [code]
   - ✅ `scripts/Validate-M6bSource.py` fail khi scene `M6bFrontend` hoặc literal protocol trong C# khác hằng số; đã chứng minh fail trên bản copy ngoài repo (scene lệch, literal 2, hằng số 5 mà scene 4). [tĩnh]
   - ✅ `M6bProjectTools.Validate` từ chối khi scene ≠ hằng số; code đã biên dịch trong batchmode (0 `error CS`). **Chưa chạy** nhánh kiểm tra này trong Unity. [offline batchmode: chỉ compile]
   - ⏳ Còn lại: chạy `M6bProjectTools.Validate` khi được yêu cầu; quyết định có gỡ hẳn việc ghi scene khỏi `FemaleGameplayTools`/`MaleRagdollV2Tools`/`SessionFlowProductionTools` không (hiện vẫn mở và lưu scene, chỉ là không còn đổi giá trị); `FemaleGameplayTools.Prepare` vẫn ghi đè `FemaleCharacterVisual.prefab`.
2. **Đồng bộ phụ kiện**: thêm AccessoryId vào identity `M0aCapsule` theo mẫu HairId; nâng protocol 4→5 theo [CLAUDE.md](../CLAUDE.md#protocol-mạng). [code]
3. **Test hai máy thật** với cùng build, hai tài khoản, phòng mới; ghi lại bằng chứng theo loại.

## Vấn đề còn mở / nợ kỹ thuật

- Fallback hair ID `"hair.default"` (`Scripts/M1/M1CharacterVisual.cs:65`, `Scripts/M3/M3ModelVisual.cs:59`) không có trong catalog (catalog dùng `hair.default.male/female`). [code]
- `M6b/UI/Match.uss:105` còn rule dash 136×100 cũ, bị rule ở `:141` (90×108) ghi đè. [code]
- `Assets/InputSystem_Actions.inputactions` là template Unity, không được dùng, binding khác phím thật. [code]
- Build Settings còn 7 scene (M0a, M4a–c, SampleScene…); chỉ M6bFrontend được build. [code]
- File `.asset` lớn được commit mà không dùng Git LFS (không có `.gitattributes`): `FemaleBodyExpressions.asset` 12 MB, `Female_Stunned_NoNormalEyes.asset` 11 MB, `MaleBodyExpressions.asset` 8 MB, `SeatedCrowd.asset` 5 MB…; pack repo khoảng 834 MB. [code]
- `M6bProjectTools.BuildVerified` (và `scripts/Build-M6bWindows.ps1`) ghi đè thư mục cố định `Builds/M6bWindows/`, trái quy tắc giữ build cũ. [code]
- Chưa kiểm tra khe eo của outfit **nữ** (lỗi hở eo mới được sửa cho Tracksuit nam v003). [docs]
- Không có Unity Test Framework: gói có trong manifest nhưng không có asmdef/Tests; mọi kiểm tra là `-executeMethod` hoặc menu. [code]
- Manifest build (`Editor/M6bCurrentBuildTools.cs`, dòng `RagdollSchema=…`) mới ghi OutfitId/HairId; khi làm sync phụ kiện (backlog 2) phải thêm AccessoryId vào manifest. [code]
- `FemaleGameplayTools.Prepare` và `MaleRagdollV2Tools.Prepare` vẫn ghi đè prefab/material và lưu scene nếu bị gọi (chỉ không còn đổi protocol): Female ghi đè `Resources/FemaleCharacterVisual.prefab`, `DD_Female_Ragdoll_v002.prefab`, material nữ; Male (hiện bị chặn bởi prefab v002 đã có) tạo lại asset ragdoll nam. [code]

## Quy ước đã chốt

- Root gameplay ở chân; collider đứng 1,8 m, crouch 0,8 m, bán kính 0,35 m. Cosmetic (tóc, outfit, phụ kiện, VFX) không tham gia hitbox.
- HIGH/LOW, damage, authority, snapshot và ragdoll giữ theo source hiện hành. Crouch không được miễn HIGH; bóng gây hit khi chạm capsule và thỏa điều kiện damage.
- Chỉ quay camera gameplay ở tốc độ thật. Góc chẩn đoán, slow motion và ảnh kiểm tra phải xóa sau khi xử lý xong lỗi. Clip hiện hành ở `DodgeDislodge_Art/Previews/Current/Gameplay/`.
- Chỉ tạo build khi người dùng yêu cầu hoặc nhiệm vụ bắt buộc cần build. Cập nhật file này thay vì tạo báo cáo bàn giao riêng.
