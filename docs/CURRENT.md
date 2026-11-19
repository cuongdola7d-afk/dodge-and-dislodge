# Dodge & Dislodge — trạng thái hiện hành

Cập nhật: 2026-11-20 (tổ chức lại 2026-11-14 từ bản 2026-11-13; nguyên văn ở [archive/CURRENT_2026-11-13.md](archive/CURRENT_2026-11-13.md)).
Quy tắc làm việc và protocol: [../CLAUDE.md](../CLAUDE.md). Chi tiết từng phần ở doc chủ đề, link trong bảng.

Ký hiệu: **[code]** đã đối chiếu source/asset ngày 2026-11-14 · **[docs]** chỉ theo ghi chép cũ, chưa đối chiếu lại.

## Build mới nhất

| | |
|---|---|
| Thư mục | `Dodge&Dislodge/Builds/M6bWindows_20261120_Character_v001/DodgeDislodge.exe` (build lúc 2026-11-19T18:27:52Z; BuildGUID `44a292995f044a6b938f93a79a72791a`) |
| Loại | Windows x64 Development, Unity 6000.6.5f1, scene `M6bFrontend` |
| Protocol | **5** (không đổi từ `AccessorySync_v001`). Không ghép với build protocol 4 trở về trước. Hai peer phải dùng cùng một build. |
| Revision nguồn | `ce3472ebaa82aad3a0583c2838fcd495700ea96a72ff91b896fee83015e3c85c` (`SessionFlowRevision` trong manifest = `Assets/Resources/SessionFlowRevision.txt`). [code] |
| Manifest | `M6b-build.txt` trong thư mục build |
| Commit nguồn | `a70e0092` "ui: fix Character foot shadow, lobby idle gestures, sex toggle border/female icon, and APPLY primary state" (công cụ kiểm tra ở `1cd27980`). Build bằng `M6bCurrentBuildTools.Build` qua `Temp/M6bCurrentBuild.request` (Development, không Prepare, tự chạy `M1CrouchRegressionChecks.Run` + `M6bProjectTools.Validate`) trực tiếp trên repo chính. `SessionFlowRevision` là file lưu sẵn, không tính lại, nên trùng Overlay_v001. |
| Trạng thái | **Chưa test exe.** Nội dung mới so với `Dialogs_v001`: lần sửa 019 — màn Character: sửa bóng dưới chân xem trước (dùng shader `Resources/ItemPickupMarker` có tách alpha blend + lưới đĩa tròn 48 múi dưới hai bàn chân và thân, tránh lỗi mất biến thể `_SURFACE_TYPE_TRANSPARENT` của `URP/Unlit` trên exe), bỏ hai nút `◀`/`▶` và giữ `RESET VIEW` ở giữa, tái sử dụng bộ idle + cử động tại chỗ (`LobbyIdleSoft`, `LobbyScratchHead`, `LobbyLookAround`) từ Room Lobby mà không lệch phụ kiện hay reset khi đổi đồ/giới tính, ẩn dòng `"Saved look · Drag to rotate"`, sửa viền navy kín 4 phía cho công tắc `MALE/FEMALE` (hai nửa 50/50 không tràn ở 1080p/720p), thay chân dung `Portrait_Female.png` bằng ảnh render 3D từ model nữ tóc mặc định không băng đô, và cho nút `APPLY` sáng kiểu nút chính xanh `#0A94E3` chữ trắng ngay khi có thay đổi ([ui.md](ui.md)). Bằng chứng: ảnh trước/sau + chuỗi 8 khung idle + kiểm tra bố cục tự động 1080p/720p ở `019_2026-11-20_character-sua-loi-idle`; `SettingsCheck` (62 check, 0 fail), `CosmeticQualityCheck` PASS, `Validate-M6bSource.py` + `Test-JoinABSource.py` PASS, `M1CrouchRegressionChecks` + `M6bProjectTools.Validate` PASS khi build. |

Build đối chứng còn trên máy (kiểm 2026-11-20): `Dialogs_v001` (lần sửa 018), `Buttons_v001` (lần sửa 017), `Ball_v001` (lần sửa 016), `Controls_v002` (lần sửa 013), `Controls_v001` (lần sửa 012), `Overlay_v002` (lần sửa 011), `Overlay_v001` (overlay v002 lần 010), `HudV004_v001` (HUD v004, overlay cũ), `MatteCharacter_v001` (protocol 5, HUD v003), `ArenaColor_v001` (protocol 5, chất liệu URP Lit, có lỗi vật liệu khi đổi Low/High), `LookV003_v001` (protocol 5, tường kem cũ), `AccessorySync_v001` (protocol 5, revision `51e84bf0…`, look v002; đã test tay đồng bộ phụ kiện). Các build cũ hơn (`HairHud_v001`, `SessionFlow_v004`, `SessionFlow_Baseline_v007`, `Accessories_v002`, `Character_v001` cũ, `MainMenu_v001`, `HUD_v003`, `Crowd_v001`, `GraphicsLowHigh_v001`) **không còn** trong `Builds/` lúc kiểm. Cách build/chạy: [build-and-test.md](build-and-test.md).

## Tính năng hiện hành

| Tính năng | Phiên bản | Mạng | File chính | Chi tiết |
|---|---|---|---|---|
| Session / phòng / countdown | SessionFlow v001 | DA, 2 người, mã phòng | `Scripts/M0a/M0aSessionController.cs`, `Scripts/M0b/M0bRoomClock.cs` | [networking.md](networking.md) |
| Tóc | Hair v002 + sync v001 | **Đồng bộ** (HairId) | `Scripts/M0a/M0aCapsule.cs`, `M1HairCatalog`, `M1CharacterVisual` | [characters.md](characters.md) |
| Outfit | Collection v003, Tracksuit nam v003 | **Đồng bộ** (OutfitId) | `M1OutfitCatalog`, `Resources/OutfitCatalog.asset` | [characters.md](characters.md) |
| Phụ kiện | Accessories v002 + sync v001 | **Đồng bộ** (AccessoryId, protocol 5); đã test Editor + exe cùng máy, input thật: đạt | `Scripts/M0a/M0aCapsule.cs`, `M1AccessoryCatalog`, `M1AccessoryPresentation`, `Resources/AccessoryCatalog.asset` | [characters.md](characters.md) |
| Main menu / Play UI | Play UI v001 | — | `M6a/UI/Play.uss`, `Resources/PlayUI/` | [ui.md](ui.md) |
| Màn Character | **Lần sửa 019** (2026-11-20): bóng đổ mềm dưới chân (shader `ItemPickupMarker` + lưới đĩa tròn 48 múi), bỏ `◀`/`▶` giữ `RESET VIEW`, idle + cử động tại chỗ (`LobbyIdleSoft`, `LobbyScratchHead`, `LobbyLookAround`) giữ nguyên khi đổi đồ/giới tính, ẩn dòng `"Saved look · Drag to rotate"`, công tắc `MALE/FEMALE` viền navy kín 4 phía + chân dung nữ render 3D `Portrait_Female.png`, nút `APPLY` sáng xanh `#0A94E3` khi có thay đổi. Build `Character_v001` | local (`M1AppearanceStore` / `PlayerPrefs`) | `M6aFrontend.Character.cs`, `M6aLobbyPreview.cs`, `M6a/UI/Character.uss`, `M6a/UI/Frontend.uxml`, `Resources/CharacterUI/Portrait_Female.png` | [ui.md](ui.md) |
| Room Lobby | v003 | đọc outfit/tóc/phụ kiện qua mạng | `M6aRoomPresenter`, `Editor/RoomLobbyTools.cs` | [ui.md](ui.md) |
| HUD trận | **HUD v004** (lần sửa 009, 2026-11-17): khung 3D, chân dung theo kiểu tóc (**đã chốt: 12 ảnh render 3D từ model**, không dùng ảnh AI), tim vector, Q/E mới, pill bóng có vòng màu, nút bánh răng; bỏ tên, thẻ Dash, ESC MENU. Ô tỉ số/đồng hồ/NEXT SHRINK/stamina/CHARGE giữ nguyên. Đã chụp trong Editor; **chưa test exe** | đọc HairId/giới đã đồng bộ (protocol 5 không đổi) | `M6b/UI/Match.uxml`, `Match.uss`, `M6bHudPresentation`, `M6bHudShapes`, `Resources/HudPortraits.asset` | [ui.md](ui.md), [art-pipeline.md](art-pipeline.md#chân-dung-hud) |
| Di chuyển / nhảy / air control | Smooth Movement v001 + Air control v001 | snapshot | `M1Movement`, `M4c/MovementSettings.asset` | [gameplay.md](gameplay.md) |
| Vật phẩm | Heal v002, Glue v001, Glove/Fireball v003, Pickup FX v001 | snapshot | `M4bPrototype`, `UtilitySettings.asset` | [gameplay.md](gameplay.md) |
| Co sân + nháy đỏ | M4c + Shrink flash v001 | snapshot | `M4cSettings`, `M4c/ShrinkSettings.asset` | [gameplay.md](gameplay.md) |
| Đồ họa Low/High | v001 + Look v003 + Arena colour v001 (2026-11-15: grading ấm, Bloom/Vignette nhẹ, cookie mềm; tường be ấm, khung thép xanh) — có trong build `ArenaColor_v001`; đã chụp trước/sau trong Editor, **Arena colour chưa xem trên exe** | — | `M6bGraphics`, `Resources/GraphicsRefinement.asset`, `Art/Graphics/Lookdev_v003/`, `Art/Arena/SchoolGym/Revision_v003/*.mat` | [graphics.md](graphics.md) |
| Bóng dễ nhìn | **Lần sửa 015 + 016** (2026-11-18): bóng **C xanh chanh, viền navy**; bóng đổ mềm theo độ cao; vệt 1,3 m màu đội chỉ cho bóng còn gây sát thương; vòng điểm rơi HIGH (`M0dBallRules.PredictFloorContact`); vòng chờ nhặt màu bên + đếm giờ PICKUP; bóng Free nhạt đi. Build `Ball_v001` | local (suy ra từ snapshot đã đồng bộ; protocol 5) | `M0dArena`, `M0dBallRules`, `M4c/BallSettings.asset` (`BallVisualMaterialOverride`), `Art/Props/DodgeballVariants_v001/` | [graphics.md](graphics.md) |
| Chất liệu nhân vật | Shader stylized v001 **bản mờ B** cho toàn nhân vật (thân lần 007; tóc, băng đô, viền, quần, outfit, phụ kiện vải/nhựa lần 008, 2026-11-16); giữ URP Lit cho mắt và phụ kiện kim loại/kính. Lỗi vật liệu cũ khi đổi Low/High đã sửa (lần 008). Đã chụp trong Editor; có trong build `MatteCharacter_v001`, **chưa test exe** | — | `Art/Graphics/CharacterStylized_v001/`, `Resources/GraphicsRefinement.asset`, `Scripts/M1/M1ToyLook.cs` | [graphics.md](graphics.md) |
| Overlay trận + Settings | **Overlay v003** (lần sửa 012, 2026-11-17: màn Controls chỉ-xem mở từ Settings; Reconnecting / Connection lost / Connection restored / Get Ready theo ảnh tham chiếu; lần 013: keycap/icon chuột to hơn, câu chữ Connection lost) trên nền **Overlay v002** (lần sửa 010, chỉnh thêm ở lần 011: số điểm to và đậm, thanh gạch navy, tia cúp, dải đáy Settings, tiêu đề mục to): Match Menu, Leave, Victory/Defeat, Round Won/Lost theo ảnh tham chiếu; Settings dùng chung menu chính và trong trận (Master Volume, Background Slideshow, Window Mode, Resolution, Quality, VSync, FPS Limit; KEEP 10 s; RESET/BACK). Get Ready và các màn mất kết nối giữ nội dung. Người dùng đã test exe Overlay_v001 (lần 010); bản lần 011 chỉ chụp trong Editor | local (PlayerPrefs) | `M6b/UI/Match.uss`, `M6bSettingsView`, `M6bUserSettings`, `Resources/UI/SettingsView.uss` | [ui.md](ui.md) |
| Kiểu nút | **Lần sửa 017 + 018** (2026-11-18): menu chính chỉ chữ (ô xanh khi hover); hộp Quit/Leave Room theo mẫu Leave Match; menu ESC phương án B (pill MENU, nút có ô icon); mọi nút chữ kem viền navy; chỉ sáng khi hover (chuột) hoặc focus sau khi điều hướng phím: xanh #0A94E3, nút rời/bỏ cuộc/thoát đỏ #D6391A; không mũi tên chọn; lý do kết thúc không đè lên điểm | local | `Scripts/M6b/M6bButtonSkin.cs` | [ui.md](ui.md) |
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

## Quy ước đã chốt

- Root gameplay ở chân; collider đứng 1,8 m, crouch 0,8 m, bán kính 0,35 m. Cosmetic (tóc, outfit, phụ kiện, VFX) không tham gia hitbox.
- HIGH/LOW, damage, authority, snapshot và ragdoll giữ theo source hiện hành. Crouch không được miễn HIGH; bóng gây hit khi chạm capsule và thỏa điều kiện damage.
- Chỉ quay camera gameplay ở tốc độ thật. Góc chẩn đoán, slow motion và ảnh kiểm tra phải xóa sau khi xử lý xong lỗi. Ảnh theo từng lần sửa ở `DodgeDislodge_Art/Previews/Current/<NNN>_<ngày>_<mô tả>/`; clip theo mốc cũ ở `Previews/Current/_cu/` (xem [build-and-test.md](build-and-test.md)).
- Chỉ tạo build khi người dùng yêu cầu hoặc nhiệm vụ bắt buộc cần build. Cập nhật file này thay vì tạo báo cáo bàn giao riêng.
- **Quy tắc vận hành (2026-11-19):** người dùng không sửa Unity khi AI làm việc; **ngừng dùng bản sao `F:\DD_hudcheck_copy`** (không xóa thư mục này, người dùng tự xóa) — mọi ảnh, test, Play Mode scripted và build chạy trên repo chính. Đóng Editor: thử `QuitEditor` trước qua `Editor-Control.ps1`; nếu từ chối hoặc quá ~60 s được kill qua `-Action ForceQuit` sau khi chờ hết biên dịch/import, dọn `Temp/UnityLockfile` và ghi rõ trong báo cáo. Vẫn cấm gửi phím/chuột/thao tác cửa sổ, cấm `git push`/`git reset --hard`/`git clean`/`git checkout -- <file>` và xóa file ngoài phạm vi việc được giao.
