# Nhân vật nam trong gameplay — bản thử v001

> **Cập nhật 18/10/2026:** xem [HIGH hai pha v001](high-flight-v001.md). HIGH attack nay giữ độ cao đến tường đầu tiên rồi dùng gravity; clip/ca HIGH rơi trước tường trong báo cáo ngày 17/10 dưới đây là bằng chứng lịch sử, không mô tả quỹ đạo hiện tại. Model, animation và capsule không đổi trong lượt HIGH.

Ngày 2026-10-17. **Đã gắn model vào player chính và chạy kiểm tra runtime tự động với hai peer NGO/UTP cục bộ.** Chơi thử bằng phím/chuột thật đang chờ người dùng rảnh; chưa kiểm tra Cloud/online hai máy, chưa hoàn thiện locomotion, động tác nhả bóng hoặc ragdoll skeleton.

## Nguồn, project và cách chạy

- Gameplay: `F:/Dodge&Dislodge/dodge-and-dislodge/Dodge&Dislodge`.
- Model: **`DD_RoundAthlete_Male_Rig_v011_CrouchFlow.blend`**, FBX trong art `Exports/Male_CrouchFlow_v001/`. Không sửa/lưu đè file Blender nguồn.
- Walk và NeutralToThrowReady: FBX đã duyệt trong `Exports/Male_ExportTrial_v001/`; nguồn action `DD_Walk_InPlace_v009_REVIEW` và `DD_NeutralToThrowReady_v009_RESTORED_v007`. Không đổi keyframe/action. NeutralToThrowReady vẫn chỉ là vào tư thế chuẩn bị.
- Scene **M6aFrontend** dùng **`Assets/M1/M1Player.prefab`**, GUID `8ac7feedd86b2354fae15d059f1a8d1a`; M6bFrontend dùng cùng prefab. Giữ GUID, hash NGO `823944367`, collider và hai NetworkBehaviour gốc. Chỉ thêm thành phần presentation.
- Unity **6000.6.5f1**, URP **17.6.0**, Input System **1.20.0**. Pipeline thực tế là `UniversalRenderPipelineAsset` từ QualitySettings; không suy từ riêng GraphicsSettings đang không gán pipeline mặc định.

Model được bật mặc định khi player có body snapshot hợp lệ. Người dùng quay lại Unity để Editor import/compile các asset mới; không cần đổi prefab hoặc scene thủ công.

Trong Editor/development build: **F6** capsule wire, **F7** model/capsule đối chứng, **F9** đổi bốn lựa chọn tóc, **F10** ẩn/bật tóc. Capsule object vẫn theo vòng đời body, chỉ renderer bị ẩn khi dùng model. Không vẽ chồng hai visual trong chế độ model thông thường.

Để chơi thử local không cần Cloud: ở scene M6aFrontend hoặc M6bFrontend, đang dừng Play, chọn **Dodge & Dislodge → Male trial → Start local human-input trial**, rồi click Game View. Công cụ tạo hai peer NGO/UTP thật với metadata Auth/Lobby giả lập; player local dùng nguyên đường `M1Movement.Update`/`M2Prototype.Update`. WASD, Ctrl, Space, Alt, F nhặt bóng, chuột charge/nhả theo code hiện có; F5 xem camera bên hông. Stop Play để bỏ các đối tượng fixture. Chưa xác minh trực tiếp các thao tác này trong lượt bàn giao vì người dùng đang dùng máy.

Chơi theo luồng frontend/session bình thường vẫn spawn prefab chính đã gắn model. Lượt này chưa xác minh tạo/join phòng Cloud hoặc GUI hai máy.

## Nhánh visual và bộ điều khiển

```text
M1Player                         ← root gameplay / collider / NGO không đổi
├─ Capsule mesh (presentation only) ← BodyVisual cũ vẫn bị scale theo capsule
├─ Aim marker                     ← dùng màu đội hiện tại
└─ CharacterVisual               ← local position 0, rotation identity, scale 1
   └─ DD_Male_CrouchFlow_v011     ← Animator Generic + meshes/skeleton
```

Model ở feet, 1 Unity unit = 1 m, Y lên, Z trước trong không gian model; khi aim +X thì model quay theo +X. Runtime model world position bằng **`PresentationFeet`**, scale 1; reader dùng smoothing 0,06 s có sẵn của movement, không thêm tầng smoothing hoặc ghi vào root gameplay. Import globalScale=1, useFileScale/bakeAxisConversion/preserveHierarchy=true, optimizeGameObjects=false, root motion OFF, motion node **Root**, khóa root translation/rotation ở clip import. Không đưa camera, sàn, demo translation hoặc collider cosmetic vào model.

**`M1CharacterVisual` sở hữu một manual PlayableGraph duy nhất.** Không gắn thêm adapter preview `M1CrouchVisual` hoặc một Animator Controller lên skeleton này. Crouch lấy trực tiếp progress từ **`Movement.PresentationSnapshot.Crouch.Progress`**; property mới là bản đọc của effective pose mà capsule presentation đã chọn, gồm fallback body generation và authority-motion hiện có. Không tạo timer crouch mới, không ghi network snapshot từ visual.

Graph sample CrouchPoseSpace theo progress và giữ corrective vải `CrouchClothTuck`; Walk chạy danh định **1x**, đảo thời gian clip khi đi lùi. Không tăng nhịp 12 lần. NeutralToThrowReady sample theo charge fraction local; phát bóng vẫn do yêu cầu gameplay được chấp nhận, không chờ Animation Event. Crouch hiện ưu tiên toàn thân, chưa có lớp crouch-throw riêng.

Bản sửa tóc v003 được mang sang graph này: cấu hình **mọi** `SkinnedMeshRenderer` bằng `GetComponentsInChildren(..., true)`, kể cả tóc inactive; bật `updateWhenOffscreen` và `forceMatrixRecalculationPerRender`. Tóc gốc mặc định, proxy tắt; mỗi instance có đúng skeleton riêng, một lựa chọn tóc active. Không thêm physics tóc, sửa weight/rest pose hoặc kéo mesh để xử lý cập nhật.

Màu đội dùng material Blue/Orange có sẵn trên capsule và aim marker, theo stable match slot; giữ nguyên cả chín material của nhân vật. Khi body không hợp lệ, khác generation, không có slot hiện diện, ragdoll hoặc despawn: model/wire/aim được ẩn. Native ragdoll sáu khối và PhysX private scene giữ nguyên; model trở lại ở body/generation và feet mới sau recover. Chưa nối xương skinned model vào PhysX.

## Kiểm tra đã thực hiện

Không chiếm foreground hoặc gửi phím/chuột sau khi người dùng báo đang dùng máy. Kiểm tra chạy nền trong host validation có **Assets gameplay thật qua junction**, Library riêng và bản sao ProjectSettings. Package resolver của host dùng đúng source package đang cài của gameplay để tránh lỗi download/cache; Packages và ProjectSettings của project chính không đổi. Không tạo Git branch/worktree, không ghi đè scene đang mở.

Fixture mở M6aFrontend trong editor validation riêng, spawn chính M1Player bằng NGO/UTP DA trên loopback. Input tự động đi qua `M1MovementRules.Step` và owner NetworkVariable; **`M1Movement.Update`/`M2Prototype.Update` bị tắt chỉ trên instance fixture tự động**, charge gọi cùng `M2ChargeState`, pickup/throw dùng RPC thật. Ball authority simulation, swept hit, HP, native PhysX ragdoll và body recover chạy code runtime hiện có. Đây không phải chứng nhận đường input phím/chuột/focus/menu thật.

| Kiểm tra | Kết quả / phạm vi |
|---|---|
| Import và skinning | PASS: Generic avatar, 20 bones, max 2 influences, 0 vertex thiếu weight, không collider cosmetic |
| Đứng, tiến/lùi/ngang giữ aim | PASS runtime scripted; source speed giữ 4,5 m/s; walk danh định còn trượt chân |
| Crouch, nhả sớm, đảo chiều, crouch move | PASS, owner/reader sample đúng effective progress ở frame render; chưa có crouch locomotion clip |
| Tóc gốc/proxy, ẩn/bật | PASS trong fixture; một lựa chọn hiển thị, tất cả cờ cập nhật skinning bật |
| Capsule đối chứng | PASS, model tắt/capsule renderer bật, không chồng hình |
| Pause và scoped restore | PASS qua mute heartbeat → lease 2 s → ACK/countdown 3 s → resume hiện có, không đổi timeout. Progress giữ nguyên khoảng **0,369** và **0,402** ở hai góc quay |
| Jump/dash | PASS gameplay trong fixture; chưa có clip riêng, model giữ pose đơn giản |
| Nhặt, charge, nhả | PASS pickup/throw RPC; endpoint ThrowReady local đạt; yêu cầu ném được chấp nhận ngay, không chờ animation |
| HIGH còn gây damage, giao visual nhưng ngoài capsule | PASS, có đo sphere/triangle trên mesh đang render và gap capsule dương; HP không giảm |
| LOW và HIGH rơi thấp ở full crouch | PASS: mỗi ca HP 3 → 2, đúng một damage event, native ragdoll → replacement/fall → get-up → Playing |
| Ragdoll/recover và generation | PASS cả owner/reader; model/collider ẩn trong protected phase, model trở lại tại safe feet/generation mới |
| Despawn không destroy (pooling) | PASS lượt tập trung: model và aim ẩn khi NGO object đã despawn |
| Visual peer từ xa | PASS actual NGO/UTP reader, smoothing/pose/crouch/return; có camera reader riêng |
| Remote charge | PASS graph phản ứng với Charging flag được seed vào shared snapshot và replicate thật; **không kiểm tra ChargeStart RPC của module M4b** trong fixture này |
| Phím/chuột thật, GUI create/join, online hai máy | **Chưa kiểm tra** |

Regression M1/M2 và M3 pure/native PhysX đã chạy. Lượt full suite tự động, lượt tập trung và lượt quay bàn giao đều đạt các assertion tương ứng. Log còn exception `UnityEditor.Search.SearchDatabase` lúc startup như các lượt trước; không gọi toàn bộ log là sạch lỗi. Lượt ghi đầu có lỗi helper/teardown được giữ riêng trong log; lỗi truy cập peer đã hủy của recorder đã sửa và kiểm tra lại shutdown.

## Số đo, giao hình ảnh và giới hạn

| Số đo trên player instance | Đứng | Full crouch |
|---|---:|---:|
| Đỉnh toàn model, tóc gốc | 2,000 m | **1,430 m** |
| Đỉnh thân/đầu | 1,878641 m | **1,308641 m** |
| Hips | 0,640 m | **0,070 m** |
| Capsule height / radius | 1,800 / 0,350 m | **0,800 / 0,350 m** |

HIGH tâm 1,60 m, radius 0,15 m có mép dưới tham chiếu 1,45 m; full crouch tóc gốc hở khoảng **0,020 m** với đường đó. Bóng vẫn rơi theo gravity hiện có. Visual cao hơn capsule **0,630 m**, phần thân/đầu cao hơn **0,509 m**; collider không ôm silhouette.

Đã có frame bên hông mà tâm **sphere đang hiển thị** ở khoảng **1,30 m**, giao tam giác mesh nhưng còn cách capsule khoảng **0,35 m**, `CanDamage=true`, HP vẫn 3. HIGH rơi thấp hơn trong ca khác chạm capsule và HP giảm. Đo riêng vị trí render/interpolation và vị trí ball snapshot; không lấy renderer bounds làm hitbox, không thêm miễn HIGH.

Sai lệch vertex tóc tương đối Head lớn nhất khoảng **0,0009 mm**; root bone giữ position/rotation/scale local, animator không root motion. 31 file scene/ProjectSettings/Packages được đối chiếu hash giữ nguyên; 26 file nguồn art/FBX/material được đối chiếu không đổi.

Các giới hạn còn lại:

- Walk chưa khớp 4,5 m/s; sprint 7 m/s, strafe và crouch move chưa có bộ clip phù hợp. Crouch move hiện trượt pose tĩnh; jump/dash không có animation riêng.
- NeutralToThrowReady chưa phải nhả bóng. Local charge 1 s map toàn clip chuẩn bị 2 s; peer chỉ có boolean Charging nên phase là xấp xỉ, chưa đồng bộ thời gian charge chính xác khi join/recover.
- **Bóng Held vẫn ở anchor gameplay/presentation cũ**. Khi full ThrowReady, tâm bóng cách bone **Hand.R khoảng 1,30 m**; chưa coi tư thế cầm bóng đã khớp. Không tự dời điểm phóng bóng hoặc đổi mechanics để che lệch. Đề xuất lượt tới thêm socket/presentation held-ball riêng, giữ physics/launch authority.
- Ragdoll là representation khối cũ; chưa có ragdoll skeleton hoặc animation get-up cho model.
- Tóc proxy chưa là cosmetic hoàn thiện hoặc lựa chọn cosmetic được network đồng bộ. F9/F10 là debug local.
- Chưa đo hiệu năng; video 960×540 có GPU readback, BakeMesh, ghi PNG và instrumentation. Không kết luận FPS/performance từ fixture.

Lượt thử tiếp theo nên chơi bằng input thật ở camera gameplay/side, xem cảm giác HIGH/LOW với mismatch này trước khi quyết định riêng về collider hoặc thiết kế crouch. Thân cứng đã cao khoảng 1,053 m, nên không thể ép toàn silhouette vào capsule 0,8 m chỉ bằng hạ hông. Chưa tự chọn phương án thay collider, tỉ lệ hoặc làm méo thân.

## File và bằng chứng bàn giao

Thay đổi trong lượt tích hợp:

- `Assets/M1/M1Player.prefab`: nhánh CharacterVisual và references; giữ capsule/collider/network identity.
- `Assets/Art/Characters/RoundAthleteMale/`: bốn FBX, chín material, metadata import, shader wire debug và README.
- `Assets/Scripts/M1/M1CharacterVisual.cs`, `M1CharacterDebug.cs`: presentation graph/lifecycle và toggle debug.
- `Assets/Scripts/M1/M1Movement.cs`: chỉ thêm property read-only `PresentationSnapshot` và gán tại effective presentation; các thay đổi crouch có sẵn trước lượt này được giữ.
- `Assets/Editor/M1MaleIntegrationTools.cs`, `M1MaleGameplayChecks.cs`: setup/validate và fixture local.
- `Assets/Scripts/M1/M1GameplayTrialInput.cs`, `M1GameplayTrialCapture.cs`: helper chỉ compile trong Editor, không gắn lên prefab, không vào player build.

Không sửa scene M6a/M6b, UI frontend/match, movement speed/gates/timing, collider, ball physics/hit/HP, network authority hoặc ragdoll rules. Không tạo animation mới hoặc tăng polygon/bones.

Art root **`Previews/Review/Male_GameplayTrial_v001_Unity/`** có video owner camera gameplay, owner side, reader side và các đoạn tập trung; tên bắt đầu `Unity_Male_GameplayTrial_v001_`. HUD ghi scripted input/loopback và capsule progress. Pixels lấy từ **camera của runtime Play Mode** bằng `SubmitRenderRequest` trong callback sau **FinishFrameRendering**, khi Unity đã cập nhật ma trận renderer; HUD chuẩn bị ở LateUpdate. Không phải quay thao tác OS/Game View trực tiếp. Recorder không tự sample pose, advance gameplay hoặc ép cập nhật transform. Blender VSE chỉ mã hóa ảnh, resample theo timestamp realtime, có kiểm tra giải mã.

Lượt capture chạy trực tiếp trong MonoBehaviour.LateUpdate từng làm sphere MeshRenderer xuất hiện ở transform cũ dù CPU đã cập nhật. Bộ đó không dùng làm bằng chứng vị trí giao nhau; video bàn giao được quay lại ở phase sau renderer, đã đối chiếu ảnh sphere chạm đỉnh model với số đo. Đây là sửa bộ ghi, không phải đổi ball presentation hoặc logic hit trong gameplay.

Audit/log và báo cáo: art `docs/Male_GameplayIntegration_v001/`. Raw frames/lượt không dùng để duyệt ở `Previews/Unused/Male_GameplayTrial_v001/`; validation cache, backup prefab trước tích hợp và dữ liệu làm việc ở repository `_art_staging/MaleGameplayTrial_v001/` (Git ignore).

**Default khi đang Playing:** 2 SMR, 9 material/submesh, **89.608 triangles, 20 export bones**, max 2 influences, không tăng so với v011. Aim marker cũ thêm một renderer; bật wire thêm bốn LineRenderer debug, không phải geometry/xương export. Capsule và ba tóc proxy không render mặc định.
