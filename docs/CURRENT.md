# Dodge & Dislodge — trạng thái hiện hành

Cập nhật: 2026-11-15 (tổ chức lại 2026-11-14 từ bản 2026-11-13; nguyên văn ở [archive/CURRENT_2026-11-13.md](archive/CURRENT_2026-11-13.md)).
Quy tắc làm việc và protocol: [../CLAUDE.md](../CLAUDE.md). Chi tiết từng phần ở doc chủ đề, link trong bảng.

Ký hiệu: **[code]** đã đối chiếu source/asset ngày 2026-11-14 · **[docs]** chỉ theo ghi chép cũ, chưa đối chiếu lại.

## Build mới nhất

| | |
|---|---|
| Thư mục | `Dodge&Dislodge/Builds/M6bWindows_20261115_ArenaColor_v001/DodgeDislodge.exe` (build lúc 2026-11-14T21:13:55Z = 2026-11-15 04:13 giờ máy; BuildGUID `3554cb0be63142adbc586481562d5be2`) |
| Loại | Windows x64 Development, Unity 6000.6.5f1, scene `M6bFrontend` |
| Protocol | **5** (không đổi so với `AccessorySync_v001`). Không ghép với `HairHud_v001` (protocol 4) hay cũ hơn. Cùng protocol với `AccessorySync_v001` nhưng khác revision: khi test hai peer vẫn dùng cùng một build. |
| Revision nguồn | `8ab069cd5e7e85d99bdfae52a07d7cf20f7e7f1012c471179fc070d811e3beef` — **trùng với `LookV003_v001`**, vì revision chỉ băm script runtime, scene và vài asset UI/catalog, không băm vật liệu hay asset look. Phân biệt hai build bằng thư mục, UTC hoặc BuildGUID trong manifest. [code] |
| Manifest | `M6b-build.txt` trong thư mục build |
| Commit nguồn | `1b56f487` "look: arena wall/trim colours to match menu backdrop"; build theo cách A (`Temp/SessionFlowBuild.request`) ngay sau commit đó. So với `LookV003_v001` chỉ khác `sharedassets0.assets`, `boot.config` và manifest. |
| Trạng thái | **Chưa test exe.** Nội dung mới so với `LookV003_v001`: màu tường/khung sân (Arena colour v001, xem [graphics.md](graphics.md)). Vẫn gồm Look v003 và phím debug F12. Bằng chứng hình ảnh: ảnh Editor Play Mode. Phần đồng bộ phụ kiện đã test tay trên `AccessorySync_v001` (Editor + exe cùng máy, input thật, đạt); chưa test hai máy thật. |

Build đối chứng giữ nguyên: `LookV003_v001` (protocol 5, Look v003 với tường kem cũ; người dùng đã chạy và chụp F12), `AccessorySync_v001` (protocol 5, revision `51e84bf0…`, look v002; đã test tay đồng bộ phụ kiện), `HairHud_v001` (protocol 4, revision `7082f4c5…`), `SessionFlow_v004` (protocol 3), `SessionFlow_Baseline_v007`, `Accessories_v002`, `Character_v001`, `MainMenu_v001`, `HUD_v003`, `Crowd_v001`, `GraphicsLowHigh_v001`. Cách build/chạy: [build-and-test.md](build-and-test.md).

## Tính năng hiện hành

| Tính năng | Phiên bản | Mạng | File chính | Chi tiết |
|---|---|---|---|---|
| Session / phòng / countdown | SessionFlow v001 | DA, 2 người, mã phòng | `Scripts/M0a/M0aSessionController.cs`, `Scripts/M0b/M0bRoomClock.cs` | [networking.md](networking.md) |
| Tóc | Hair v002 + sync v001 | **Đồng bộ** (HairId) | `Scripts/M0a/M0aCapsule.cs`, `M1HairCatalog`, `M1CharacterVisual` | [characters.md](characters.md) |
| Outfit | Collection v003, Tracksuit nam v003 | **Đồng bộ** (OutfitId) | `M1OutfitCatalog`, `Resources/OutfitCatalog.asset` | [characters.md](characters.md) |
| Phụ kiện | Accessories v002 + sync v001 | **Đồng bộ** (AccessoryId, protocol 5); đã test Editor + exe cùng máy, input thật: đạt | `Scripts/M0a/M0aCapsule.cs`, `M1AccessoryCatalog`, `M1AccessoryPresentation`, `Resources/AccessoryCatalog.asset` | [characters.md](characters.md) |
| Main menu / Play UI | Play UI v001 | — | `M6a/UI/Play.uss`, `Resources/PlayUI/` | [ui.md](ui.md) |
| Room Lobby | v003 | đọc outfit/tóc/phụ kiện qua mạng | `M6aRoomPresenter`, `Editor/RoomLobbyTools.cs` | [ui.md](ui.md) |
| HUD trận | Gym HUD v003 + font Baloo2 v001 | — | `M6b/UI/Match.uxml`, `Match.uss`, `M6bHudPresentation` | [ui.md](ui.md) |
| Di chuyển / nhảy / air control | Smooth Movement v001 + Air control v001 | snapshot | `M1Movement`, `M4c/MovementSettings.asset` | [gameplay.md](gameplay.md) |
| Vật phẩm | Heal v002, Glue v001, Glove/Fireball v003, Pickup FX v001 | snapshot | `M4bPrototype`, `UtilitySettings.asset` | [gameplay.md](gameplay.md) |
| Co sân + nháy đỏ | M4c + Shrink flash v001 | snapshot | `M4cSettings`, `M4c/ShrinkSettings.asset` | [gameplay.md](gameplay.md) |
| Đồ họa Low/High | v001 + Look v003 + Arena colour v001 (2026-11-15: grading ấm, Bloom/Vignette nhẹ, cookie mềm; tường be ấm, khung thép xanh) — có trong build `ArenaColor_v001`; đã chụp trước/sau trong Editor, **Arena colour chưa xem trên exe** | — | `M6bGraphics`, `Resources/GraphicsRefinement.asset`, `Art/Graphics/Lookdev_v003/`, `Art/Arena/SchoolGym/Revision_v003/*.mat` | [graphics.md](graphics.md) |
| Chất liệu nhân vật | Thân, mặt, mũi/tai: shader stylized v001 **bản mờ B (`_Matte`)**, người dùng chọn 2026-11-16 (lần sửa 007); phần còn lại vẫn URP Lit. Bản bóng bị loại. Đã chụp trong Editor, **chưa có trong build** | — | `Art/Graphics/CharacterStylized_v001/`, `Resources/GraphicsRefinement.asset` | [graphics.md](graphics.md) |
| Khán giả | Crowd v001 (96 ghế) | local animation | `M1Crowd`, `GymCrowdProfile.asset` | [graphics.md](graphics.md) |

## Chưa kiểm tra

- **Online hai máy thật**: chưa chạy trên bất kỳ build M6b nào. Mọi lượt mạng gần đây là Editor + Windows Player **cùng một máy** qua phòng cloud MPS/DA thật. [docs]
- **Thao tác phím/chuột vật lý** trong Player: các lượt trước dùng input scripted/Input System ảo [docs]; ngoại lệ: lượt test tay phụ kiện 2026-11-15 dùng input thật (xem "Build mới nhất") [người dùng].
- Vòng chết → hồi sinh do bóng va chạm thật trong phòng cloud; ragdoll trong các lượt mạng được kích bằng fixture M3. [docs]
- Ảnh hưởng của `UnityConnectSettings.m_Enabled=1` mà Unity tự bật trong bản sao build. [docs]
- **Đồng bộ phụ kiện (protocol 5)** còn chưa kiểm tra: **hai máy thật** và **rejoin trong 15 s với phụ kiện**. Phần Editor + exe cùng máy đã đạt (xem "Build mới nhất"). [người dùng + code]
- Đã biết, không sửa trong lượt này: ragdoll có Short Cape thì vạt áo đứng yên (giống phía owner). [code]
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
   - ✅ `M6bProjectTools.Validate` từ chối khi scene ≠ hằng số; đã chạy trong batchmode 2026-11-15 với scene = hằng số = 5: PASS (`Logs/M6b/AccessorySync-c-validate.log`). Nhánh từ chối (scene ≠ hằng số) chưa được kích trong Unity. [offline batchmode]
   - ⏳ Còn lại: quyết định có gỡ hẳn việc ghi scene khỏi `FemaleGameplayTools`/`MaleRagdollV2Tools`/`SessionFlowProductionTools` không (hiện vẫn mở và lưu scene, chỉ là không còn đổi giá trị); `FemaleGameplayTools.Prepare` vẫn ghi đè `FemaleCharacterVisual.prefab`.
2. ✅ **Đồng bộ phụ kiện — xong 2026-11-15** (commit `3aa578a4`, build `74c85773`; test tay Editor + exe cùng máy đạt):
   - ✅ `M0aCapsule.AccessoryId` theo mẫu HairId, `M1AccessoryCatalog.ValidId` (cache, fallback `accessory.none`), `M1CharacterVisual.RequestedAccessoryId` và Room Lobby đọc từ mạng; protocol 4→5 (hằng số + đúng một dòng scene); manifest thêm AccessoryId và `AccessoryCatalogSHA256`; revision SessionFlow băm thêm `AccessoryCatalog.asset`; probe `M6bSessionFlowTrial` log dòng `ACCESSORIES` (chỉ log). [code]
   - ✅ Bằng chứng: tĩnh `Validate-M6bSource.py` (`PASS protocol … = 5`), `Test-JoinABSource.py`; offline batchmode `M1CrouchRegressionChecks.Run` (0 `error CS`), `M6bProjectTools.Validate`, `SessionFlowProductionTools.Run` (27 check, gồm 4 check `ValidId` phụ kiện). Log: `Dodge&Dislodge/Logs/M6b/AccessorySync-{b-crouch,c-validate,d-sessionflow}.log`. Sau cả ba, scene chỉ lệch đúng dòng protocol.
   - ✅ Play Mode scripted 2026-11-15: `AccessoryGameplay` qua lối vào riêng `Temp/AccessoryGameplayOnly.request` (`Editor/CharacterAccessoryGameplayOnly.cs`; không Prepare, không ghi asset/scene). Host + client NGO qua UTP loopback **trong một tiến trình**. PASS 12/12 tổ hợp (6 phụ kiện × 2 giới): ID nhân bản, remote hiện đúng phụ kiện của owner trên skeleton của remote, ragdoll và hồi phục giữ phụ kiện. Kết quả: `Dodge&Dislodge/Temp/AccessoryGameplayOnly.result` (thư mục Temp, không lưu lâu dài).
   - ✅ Build cách A 2026-11-15: `Builds/M6bWindows_20261114_AccessorySync_v001` (xem "Build mới nhất").
   - ✅ Người dùng test tay 2026-11-15 (Editor + exe `AccessorySync_v001` **cùng máy**, phòng tạo bằng mã, input thật): đạt mọi mục (chi tiết ở "Build mới nhất"). Hai máy thật và rejoin 15 s thuộc backlog 3 / "Chưa kiểm tra".
3. **Test hai máy thật** với cùng build, hai tài khoản, phòng mới; ghi lại bằng chứng theo loại.

## Vấn đề còn mở / nợ kỹ thuật

- Fallback hair ID `"hair.default"` (`Scripts/M1/M1CharacterVisual.cs:66`, `Scripts/M3/M3ModelVisual.cs:59`) không có trong catalog (catalog dùng `hair.default.male/female`). [code]
- `M6b/UI/Match.uss:105` còn rule dash 136×100 cũ, bị rule ở `:141` (90×108) ghi đè. [code]
- `Assets/InputSystem_Actions.inputactions` là template Unity, không được dùng, binding khác phím thật. [code]
- Build Settings còn 7 scene (M0a, M4a–c, SampleScene…); chỉ M6bFrontend được build. [code]
- File `.asset` lớn được commit mà không dùng Git LFS (không có `.gitattributes`): `FemaleBodyExpressions.asset` 12 MB, `Female_Stunned_NoNormalEyes.asset` 11 MB, `MaleBodyExpressions.asset` 8 MB, `SeatedCrowd.asset` 5 MB…; pack repo khoảng 834 MB. [code]
- `M6bProjectTools.BuildVerified` (và `scripts/Build-M6bWindows.ps1`) ghi đè thư mục cố định `Builds/M6bWindows/`, trái quy tắc giữ build cũ. [code]
- Chưa kiểm tra khe eo của outfit **nữ** (lỗi hở eo mới được sửa cho Tracksuit nam v003). [docs]
- Không có Unity Test Framework: gói có trong manifest nhưng không có asmdef/Tests; mọi kiểm tra là `-executeMethod` hoặc menu. [code]
- `FemaleGameplayTools.Prepare` và `MaleRagdollV2Tools.Prepare` vẫn ghi đè prefab/material và lưu scene nếu bị gọi (chỉ không còn đổi protocol): Female ghi đè `Resources/FemaleCharacterVisual.prefab`, `DD_Female_Ragdoll_v002.prefab`, material nữ; Male (hiện bị chặn bởi prefab v002 đã có) tạo lại asset ragdoll nam. [code]
- **`M1ToyLookBinding` giữ vật liệu phụ kiện cũ** (`Scripts/M1/M1ToyLook.cs:62-66`): binding chụp danh sách renderer và vật liệu lúc `Awake`; mỗi khi `M6bGraphics.Revision` đổi (đổi Low/High) nó gán lại đúng các vật liệu đã chụp. Nếu phụ kiện (hoặc áo) đổi sau lúc đó thì renderer phụ kiện nhận lại vật liệu của món cũ. Thấy ngày 2026-11-15 trong VisualCapture: Editor đang lưu Silver Helix, fixture đổi sang Headphones rồi đổi mức đồ họa → tai nghe hiện màu bạc (ảnh `20261115_stylized-check_{before,after}_gameplay-high-1start_v001.png`: cả ánh xạ cũ lẫn mới đều bị, nên không do shader). Hệ quả: (1) ảnh VisualCapture phụ thuộc phụ kiện đang lưu trong Editor; (2) trong game thật có thể xảy ra khi phụ kiện của đối phương về qua mạng sau lúc model được tạo rồi người chơi đổi Low/High. Chưa sửa. [code + ảnh]

## Quy ước đã chốt

- Root gameplay ở chân; collider đứng 1,8 m, crouch 0,8 m, bán kính 0,35 m. Cosmetic (tóc, outfit, phụ kiện, VFX) không tham gia hitbox.
- HIGH/LOW, damage, authority, snapshot và ragdoll giữ theo source hiện hành. Crouch không được miễn HIGH; bóng gây hit khi chạm capsule và thỏa điều kiện damage.
- Chỉ quay camera gameplay ở tốc độ thật. Góc chẩn đoán, slow motion và ảnh kiểm tra phải xóa sau khi xử lý xong lỗi. Ảnh theo từng lần sửa ở `DodgeDislodge_Art/Previews/Current/<NNN>_<ngày>_<mô tả>/`; clip theo mốc cũ ở `Previews/Current/_cu/` (xem [build-and-test.md](build-and-test.md)).
- Chỉ tạo build khi người dùng yêu cầu hoặc nhiệm vụ bắt buộc cần build. Cập nhật file này thay vì tạo báo cáo bàn giao riêng.
