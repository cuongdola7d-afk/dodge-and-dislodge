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
| Commit tương ứng | `9984700e` "fix: sync applied hairstyles and unify HUD typography" (2026-11-14) |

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
- Mọi tổ hợp tóc × outfit × phụ kiện × động tác về clipping (Hime chỉ mới xem preview xoay). [docs]
- Cảm giác Run v016 / Idle v016 trong gameplay thực: chờ người dùng duyệt. [docs]
- Hiệu năng (chưa có benchmark; số tam giác không phải kết luận hiệu năng). [docs]

## Tạm hoãn (theo quyết định người dùng)

- Camera, màu sân, ánh sáng, vật liệu và model nhân vật: giữ nguyên tới khi mở lại phần hình ảnh. [docs: bàn giao 2026-11-14 ngoài repo]
- Lệch hình ảnh từ điểm cầm sang điểm phóng của ThrowFlow: tạm chấp nhận. [docs]
- 2v2 / 3v3: sau khi 1v1 ổn định. [docs]

## Backlog (theo thứ tự)

1. **Sửa công cụ protocol**: bỏ/đổi lệnh hạ protocol trong `Editor/FemaleGameplayTools.cs:51` (→2) và `Editor/MaleRagdollV2Tools.cs:37` (→1); đưa protocol về một hằng số dùng chung; thêm kiểm tra `ProtocolVersion` vào `M6bProjectTools.Validate`. [code]
2. **Đồng bộ phụ kiện**: thêm AccessoryId vào identity `M0aCapsule` theo mẫu HairId; nâng protocol 4→5 theo [CLAUDE.md](../CLAUDE.md#protocol-mạng). [code]
3. **Test hai máy thật** với cùng build, hai tài khoản, phòng mới; ghi lại bằng chứng theo loại.

## Vấn đề còn mở / nợ kỹ thuật

- Fallback hair ID `"hair.default"` (`Scripts/M1/M1CharacterVisual.cs:65`, `Scripts/M3/M3ModelVisual.cs:59`) không có trong catalog (catalog dùng `hair.default.male/female`). [code]
- `M6b/UI/Match.uss:105` còn rule dash 136×100 cũ, bị rule ở `:141` (90×108) ghi đè. [code]
- `Assets/InputSystem_Actions.inputactions` là template Unity, không được dùng, binding khác phím thật. [code]
- Build Settings còn 7 scene (M0a, M4a–c, SampleScene…); chỉ M6bFrontend được build. [code]

## Quy ước đã chốt

- Root gameplay ở chân; collider đứng 1,8 m, crouch 0,8 m, bán kính 0,35 m. Cosmetic (tóc, outfit, phụ kiện, VFX) không tham gia hitbox.
- HIGH/LOW, damage, authority, snapshot và ragdoll giữ theo source hiện hành. Crouch không được miễn HIGH; bóng gây hit khi chạm capsule và thỏa điều kiện damage.
- Chỉ quay camera gameplay ở tốc độ thật. Góc chẩn đoán, slow motion và ảnh kiểm tra phải xóa sau khi xử lý xong lỗi. Clip hiện hành ở `DodgeDislodge_Art/Previews/Current/Gameplay/`.
- Chỉ tạo build khi người dùng yêu cầu hoặc nhiệm vụ bắt buộc cần build. Cập nhật file này thay vì tạo báo cáo bàn giao riêng.
