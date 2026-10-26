# Dodge & Dislodge — trạng thái hiện hành

Cập nhật: 2026-10-26.

## Gameplay đang dùng

- Unity `6000.6.5f1`, URP `17.6.0`.
- Scene chơi thử: `Dodge&Dislodge/Assets/Scenes/M6bFrontend.unity`.
- Player: `Dodge&Dislodge/Assets/M1/M1Player.prefab` với `M1CharacterVisual` và một PlayableGraph. Gameplay không dùng root motion.
- Model nam: `Assets/Art/Characters/RoundAthleteMale/DD_Male_Crouch_Model_v011.fbx`.
- Model nữ: `Assets/Art/Characters/RoundAthleteFemale/DD_Female_Model_v002.fbx`.
- Bóng: Cherry dodgeball v001; visual không có collider/Rigidbody riêng.
- Pickup: SupportItems v001 (Healpack/Power Glove/Glue Grenade), đã nối vào M4bPrototype và đóng gói trong build Heal_v001; build Arena_v003 trước đó chưa chứa các model vật phẩm này.
- Material/ánh sáng nam và nữ: ToyLook v001 qua cùng mapping. Chớp mắt, idle nhẹ, ánh nhìn và mắt choáng nằm ở lớp presentation.
- Ragdoll hiện hành: Male Ragdoll Visual v002; luật vật lý dùng chung hiện có.

## Animation hiện hành

Các FBX runtime được gom dưới `Assets/Art/Characters/Shared/Animations/`:

- `Idle`: FreeIdle v016.
- `Locomotion`: Walk v012, Run v016 cho tay không và Run v015 khi cầm bóng.
- `Crouch`: pose-space v011 và bốn hướng crouch v012.
- `Throw`: NeutralToThrowReady và Throw LOW/HIGH v013. NeutralToThrowReady chỉ đi vào tư thế chuẩn bị; chưa phải clip nhả bóng hoàn chỉnh.
- `Jump_Dash`: Jump và bốn hướng dash v012.
- `Heal`: Heal_Enter / Heal_Loop / Heal_Exit v002 dùng chung nam/nữ, Unity `.anim` bake từ pose Blender v018_HealWrap.
- `Glue`: Glue_Aim / Glue_Throw v001, mask hai tay trong cùng graph; nguồn Blender v019_Glue, không thay các clip đã duyệt.

Walk giữ nguyên bản đã duyệt. Run v016 có tay gập chủ động, khép bên thân. Idle v016 thả tay xuống. Grip/charge dùng Run v015 để giữ pose cầm bóng đã duyệt. Nam và nữ tham chiếu cùng các AnimationClip của M1Player; nữ không có thư viện clip riêng. Rig nữ đã đối chiếu đúng 20 bone, local rest transforms, parent paths và bind poses của nam; root scale 1, Generic, không root motion.

Nguồn chỉnh sửa các động tác chung mới nhất là Blender nam v019_Glue; v018/v017/v016 giữ làm đối chiếu. V019 giữ nguyên 49 Action của v018 và thêm hai Action glue v001. V018 giữ nguyên 46 Action của v017 và thêm ba Action heal v002. Với locomotion/throw, xuất lại đúng action cần sửa vào FBX tương ứng trong `Shared/Animations`, giữ file `.meta` và thiết lập Generic/avatar/root hiện tại. Cả hai diện mạo nhận thay đổi qua cùng reference trong M1Player, không phải chép clip sang nữ. Blender nữ v002 chỉ là nguồn geometry/weight/trang phục nữ.

Nữ dùng `Resources/FemaleExpressionSettings.asset` để ánh xạ body gốc → mesh có ExpressionBlink/ExpressionGazeHorizontal. Mắt và lông mi cùng khép, giữ CrouchClothTuck sẵn có. M1ExpressionSettings chọn cấu hình theo CharacterChoice, cùng một lớp biểu cảm/graph cho hai giới. Ragdoll vẫn dùng mesh bỏ mắt thường + mắt @ và halo có sẵn; không chạy chớp mắt trên ragdoll.

Số liệu nữ Unity: 119.232 tam giác, 67.045 vertex, 20 bone, 2 SkinnedMeshRenderer, 10 submesh, 9 material; tối đa 2 ảnh hưởng/vertex, 0 vertex thiếu weight. Lượt này không tăng polygon/renderer hoặc sửa rest pose/weight; mesh biểu cảm giữ nguyên base vertices/triangles/weights và thêm 2 blendshape. Material nữ dùng lại các material cartoon khớp palette của nam, không nhân bản bộ material. Chưa kết luận hiệu năng từ số lượng tam giác.

Nguồn chỉnh sửa giữ tại `F:\Dodge&Dislodge\DodgeDislodge_Art\Blender`:

- `DD_RoundAthlete_Male_Rig_v019_Glue.blend` — nguồn mới nhất, thêm glue v001.
- `DD_RoundAthlete_Male_Rig_v018_HealWrap.blend` — đối chiếu heal v002, giữ nguyên.
- `DD_RoundAthlete_Male_Rig_v017_Heal.blend` — đối chiếu heal v001, giữ nguyên.
- `DD_RoundAthlete_Male_Rig_v016_RunIdleArms.blend` — đối chiếu trước heal.
- `DD_RoundAthlete_Female_Rig_v002.blend`
- `DD_Dodgeball_Cherry_v001.blend`

Các export cần thiết được giữ tại `F:\Dodge&Dislodge\DodgeDislodge_Art\Exports`. Không xóa Action trong các file Blender chỉ vì chưa export.

## Cách chạy

Build mới để test: `Dodge&Dislodge/Builds/M6bWindows_20261026_Glue_v001` (Windows64 Development, khoảng 237 MiB). Có Glue v001 và Heal v002 trên scene M6bFrontend hiện hành. Chạy `Play_Glue.cmd` (nam) hoặc `Play_Glue_Female.cmd` (nữ). Chép **cả thư mục** sang laptop và dùng cùng build trên hai máy; schema utility mới không tương thích build Heal/Arena cũ. BuildPipeline và validation hiện có PASS; 1.088 file nguồn không đổi; packed assets đã xác nhận GlueVisualSettings/Glue_Aim/Glue_Throw/GlueMilk/HealVisualSettings. Manifest `M6b-build.txt` ghi hash và phạm vi kiểm tra. Chưa kiểm tra gameplay/online hai máy mới trong lượt đóng build này; giữ kết quả Play Mode/scripted của phần Glue bên dưới. Build cũ giữ nguyên.

Build đối chiếu trước Glue (chưa có sửa heal v002): `Dodge&Dislodge/Builds/M6bWindows_20261025_Heal_v001` — sân SchoolGym v003, SupportItems v001 và ba clip Heal dùng chung nam/nữ. Chạy `Play_Heal.cmd` (nam) hoặc `Play_Heal_Female.cmd` (nữ). Giữ nguyên các build Arena/RunArms trước làm đối chiếu.

Build đối chiếu gần nhất: `Dodge&Dislodge/Builds/M6bWindows_20261024_Arena_v003` (chưa có SupportItems/Heal mới).

Build Windows giữ làm đối chiếu (hình ảnh sân v002): `Dodge&Dislodge/Builds/M6bWindows_20261024_Arena_v002` (khoảng 232 MiB cho cả thư mục).

Bản đối chiếu giữ nguyên: `Dodge&Dislodge/Builds/M6bWindows_20261024_RunArms_v003`.

Build Heal_v001 (theo yêu cầu tạo bản chơi thử ngày 2026-10-25): Windows64 Development, Unity6000.6.5f1, khoảng 236,9 MiB. Dùng scene M6bFrontend đang lưu, từ bản sao độc lập Assets/Packages/ProjectSettings; không chạy Prepare hoặc tái tạo scene/player. Đối chiếu cả 1.047 file nguồn không đổi và các input build chính giống nguồn. BuildPipeline thành công; kiểm tra packed contents xác nhận HealVisualSettings, đủ ba `.anim`, prop healpack mở nắp và cả ba FBX vật phẩm có trong Player. Crouch/serialization, M6b asset validation, Heal import/root và M4b priority PASS. Manifest `M6b-build.txt` trong thư mục build ghi hash nguồn/assembly/exe và phạm vi xác minh.

- `Play_Heal.cmd` mặc định nam; `Play_Heal_Female.cmd` chọn nữ. Launcher bật ToyLook/biểu cảm, không tự đăng nhập hoặc vào phòng.
- Để thử heal: nhặt healpack vào Q/E, cần HP chưa đầy, nhấn phím ô chứa vật phẩm. Luật 2,5 giây, hủy khi có input di chuyển mới và bị hit giữ nguyên. README_Test.txt kèm build ghi cách thử.
- Sang laptop phải chép **toàn bộ thư mục Heal_v001**, gồm exe/Data/MonoBleedingEdge/DLL; hai máy dùng cùng bản và tạo phòng mới.
- Đã chạy exe headless: có Frontend ready + Match presentation initialized, không thấy exception; có Curl35 connection-reset. Đây chỉ là kiểm tra khởi động, chưa xác minh đồ họa/animation trong Player, phím thật hoặc Cloud/Relay hai máy. Video/85 assertion heal trước đó là Unity Editor Play Mode cục bộ, không thay bước duyệt Player này. Log `Dodge&Dislodge/Logs/M6b/Heal_v001-build.log` và `Heal_v001-smoke.log`.

Editor và build Arena_v003 dùng hình ảnh sân v003 bên dưới. Đợt polish ban đầu không tạo build; sau đó đã tạo bản Windows riêng theo yêu cầu người dùng, không ghi đè hai build đối chứng.

- Build Arena_v003: chạy `Play_Arena.cmd`, mặc định nhân vật nam. Có thể chạy `Play_Arena.cmd -dd-character female` để thử nữ. Launcher bật ToyLook và biểu cảm; không tự đăng nhập hoặc tạo phòng.
- Khi chép sang laptop, chép toàn bộ thư mục Arena_v003, gồm exe, Data, MonoBleedingEdge và các DLL. Hai máy dùng cùng bản này, tạo phòng mới; không ghép với build RunArms cũ.
- Build Arena_v003: Windows64 Development, Unity6000.6.5f1; scene nguồn và bản sao build cùng SHA256 `0243a359e959971daf8561a0b13adafe7d2b84e89afb43d08e5bd33ad7815eca`. Crouch/serialization và M6b asset validation PASS, BuildPipeline thành công. Smoke headless thấy Frontend ready + Match presentation initialized, không thấy exception; có Curl35 connection-reset. Chưa xác minh đồ họa trong Player, phím/chuột thật hoặc Cloud/Relay hai máy ở lượt build này. Manifest `M6b-build.txt` ghi hash scene/profile/prefab/pipeline/assembly; log ở `Dodge&Dislodge/Logs/M6b/Arena_v003-*.log`.
- Trong Editor: `Assets/Resources/CharacterTestSettings.asset` → LocalCharacter = Male/Female trước khi spawn player. Lựa chọn dùng NetworkVariable CharacterChoice hiện có; hai máy có thể chọn khác nhau.
- Cờ chạy `-dd-character female` / `-dd-character male` ghi đè lựa chọn local. Biểu cảm nam/nữ bật mặc định trong source hiện hành: chớp mắt 0,15 giây, nghỉ ngẫu nhiên 3–6 giây; pause dừng đồng hồ, ragdoll dùng mắt @. Có thể tắt bằng `-dd-expression off` hoặc menu `Expressions OFF` trong Play Mode. Cartoon dùng menu `Dodge & Dislodge/Art Trial/Toy materials and lighting` hoặc cờ `-dd-male-look toy`.
- Có thể truyền các cờ test hiện có sau launcher; không coi loopback là kiểm tra online hai máy.
- Build Arena_v002 phản ánh scene `M6bFrontend` tại thời điểm build sân v002, trước đợt polish v003, gồm thư viện nhân vật/animation và biểu cảm nam/nữ khi đó. Không chạy Prepare để dựng lại player hoặc scene khi build. Bản đối chiếu RunArms v003 vẫn phản ánh asset trước cập nhật biểu cảm nữ/sân mới.
- Build Windows64 Development thành công với Unity6000.6.5f1; kiểm tra crouch/serialization và M6b asset validation PASS. Đã mở exe ở chế độ headless và thấy Frontend ready cùng Match presentation initialized, không có các exception startup đã kiểm tra. Log có Curl35 (Recv failure: Connection was reset); lượt smoke không xác minh Cloud/Relay, hình ảnh trong Player hoặc thao tác thật/online hai máy. Manifest M6b-build.txt ghi GUID, hash assembly/scene/profile và kích thước sân; thư mục build cũ không bị ghi đè.
- Sửa mặc định biểu cảm ngày 2026-10-24: trước đó cả hai asset Enabled=0, trong khi fixture video gọi SetTrial(true), khiến video có chớp mắt nhưng Play thông thường không có. Đã đổi Enabled=1; Boot đọc khi khởi động/Play lại. Build Arena_v002 đã đóng gói cấu hình mới; lượt smoke build chưa kiểm tra hình ảnh chớp mắt trong Player.

## Video hiện hành

Thư mục chuẩn: `F:\Dodge&Dislodge\DodgeDislodge_Art\Previews\Current\Gameplay`.

`Heal_Closeup.mp4`: **clip cũ v001, không dùng để duyệt vòng quấn v002**. Bổ sung theo yêu cầu xem cận cảnh ngày 2026-10-25; 13,04 giây, 1280×720 H.264/24 fps, tốc độ thật. Nam góc 3/4 và góc nghiêng, sau đó nữ góc 3/4; thấy Enter → Loop → Exit, nắp healpack, cuff và dấu cộng. Quay player thật trong Unity Play Mode với scripted NGO/UTP localhost; chỉ đổi camera ở bản sao project, không sửa clip, rig, gameplay hoặc camera/build chính. Đã xem các frame giải mã MP4. Giữ thêm clip này theo yêu cầu riêng; ảnh chẩn đoán/project/frame tạm đã dọn.

`Heal_Gameplay.mp4`: bản heal v002 hiện hành, camera gameplay/tốc độ thật trong Unity Play Mode. Build Heal_v001 vẫn chứa động tác/VFX cũ; bản v002 hiện thử trong Editor.

`SupportItems_Gameplay.mp4`: vật phẩm v001 trong scene M6bFrontend/sân v003, Unity Play Mode, camera gameplay/HUD thật, 25,75 giây / 1280×720 / H.264 / 24 fps. Mở đầu là ba model cạnh nhân vật và bóng, sau đó nhặt Q/E, đầy slot, heal, glove + ném, glue/zone, peer dùng vật phẩm, pause/resume và hit/recover. Scripted input với hai NetworkManager NGO/UTP localhost, Auth/Lobby giả lập; peer renderer dùng cùng hàm Render và snapshot thật đã nhận qua mạng. Không phải thao tác thật hoặc online hai máy. Thời gian thật trong phần quay, frame được đặt theo timestamp (nearest), không nội suy động tác. Chú thích ARENA v003 là scene đang quay.

`Arena_Gameplay.mp4`: hình ảnh sân v003, Unity Play Mode, camera gameplay kèm HUD hiện hành; 39,50 giây, 1280×720, H.264/24 fps. Có di chuyển, charge LOW/HIGH, bật tường, hit/recovery, warning và co sân tới 20%. Scripted input/2 peer NGO+UTP localhost, Auth/Lobby giả lập; không phải thao tác thật hoặc online hai máy. Cắt đoạn teleport chuyên kiểm tra clamp, giữ thời gian thực trong các đoạn còn lại. Subtitle chỉ chú thích công cụ quay, không phải HUD mới.

Video hiện hành: `Characters_MaleFemale_Gameplay.mp4`, quay từ camera gameplay Unity Play Mode, tốc độ thật, scripted input/NGO+UTP localhost. Không phải online hai máy hoặc thao tác bàn phím thật. Hai diện mạo thực hiện chuỗi locomotion/crouch/jump/dash/charge-ném; có hit/ragdoll/recovery, đổi diện mạo, pause/resume. Không giữ ảnh chẩn đoán hoặc clip chậm.

Kiểm tra nữ ngày 2026-10-24: 39 assertion PASS, 698 frame telemetry, video 36,58 giây / 960×540 / 24 fps. Kiểm tra rig bằng Unity import, kiểm tra nhân vật trên player thật với 2 NGO/UTP peer cục bộ; thêm observer vào muộn nhận đúng CharacterChoice đã đồng bộ. Late join mới kiểm tra dữ liệu diện mạo, chưa quay/chứng minh hình ảnh của observer. Grip sau hiệu chỉnh đo khoảng hở 0,0125–0,0240 m; tóc bật lại đúng một renderer, cloth corrective trả về 0 khi đứng. Đổi nam/nữ và body generation không tạo lại thư viện animation.

Video camera toàn sân không đủ để chốt mọi chi tiết xuyên hình nhỏ ở lông mi/váy và frame blend. Chưa có kiểm tra hình học toàn bề mặt cho mọi frame nữ hoặc kiểm tra online hai máy; không kết luận không còn xuyên hình trong mọi tình huống. Không có thay đổi gameplay để xử lý trình diễn. Nguồn nữ v002, FBX và weight giữ nguyên; không xuất lại Blender chỉ để tăng phiên bản.

## Sân v002 / hình ảnh nhà thi đấu v003

Scene hiện hành M6bFrontend. Profile gameplay vẫn là `Assets/Art/Arena/SchoolGym/Revision_v002/RoomWalls_v002.asset`; SHA256 không đổi so với build Arena_v002. Một unit = 1 m; tâm (0,0,0), vạch giữa X=0, sàn Y=0.

| Thông số gameplay | Giá trị giữ nguyên |
|---|---:|
| Toàn sân X × Z | 34,28 × 29,10 m |
| Mỗi nửa sân | 17,14 × 29,10 m |
| Mặt bật X / Z | ±17,14 / ±14,55 |
| Motion khởi tạo X | ±7,1417 m |
| Spawn round / recovery trước co X | ±8,57 m |
| Capsule radius | 0,35 m |
| Clamp trái / phải X | [−16,79;−0,35] / [0,35;16,79] |
| Clamp Z | [−14,20;14,20] |

Không phục hồi vách quây cũ. Bóng vẫn dùng mặt phẳng tường giải tích không giới hạn Y; sàn collider giữ dày0,3 m/tâm Y=−0,15, renderer ẩn. Props không có collider. Movement, spawn, utility, hồi phục, shrink, bóng/damage/network và thư viện nhân vật không sửa. Bóng Free vẫn spawn X=±4/Z=0/Y=0,21; utility inset0,8 m theo safe bounds; recovery tại tâm nửa safe area. Co sân vẫn 60/90/120/150/180 giây, warning3 giây, safe area80/60/40/20/0%; phòng/tường/sàn cố định.

Asset hiển thị: `Assets/Art/Arena/SchoolGym/Revision_v003/SchoolGym_v003.prefab`; nguồn dựng `Assets/Editor/GymArenaPolishTools.cs`. Giữ nguyên toàn bộ asset v002. Tường cùng mặt bật cũ; phần tường trên được kéo dài ngoài khung tới22 m để không lộ đầu tường/mặt ngoài từ camera toàn sân. Không dựng trần che camera; phần thấp phía camera là cutaway. Lối lên khán đài nằm ngoài bounds và chỉ trang trí, không mở đường di chuyển ra sân.

Sàn dùng một mesh phẳng có tangent/UV theo mét, tile14,4 × 4,48 m; ván3,6 × 0,28 m, mối nối so le, màu biến thiên nhẹ. Maple_Staggered_1024.png và normal512 rất nhẹ, không bake bóng/nắng vào Base Color. Material Maple_Satin_Clearcoat dùng URP Lit sẵn có, workflow Specular, SpecColor lưu trong material0,17, smoothness0,48, normal scale0,22 để gợi lớp phủ satin; không dùng shader riêng hoặc lớp mesh gỗ chồng. Viền coral tươi hơn, vạch trắng/xanh/cam giữ chức năng trang trí. Không còn dải gỗ rộng phía ngoài phòng.

Ánh sáng: `Gym_Daylight.asset` qua M1ArenaLayout.LightingOverride. M1ToyLook.ApplyEnvironment là nơi duy nhất áp ánh sáng lúc Play, vẫn dùng mapping material nhân vật đã duyệt; không có script thứ hai ghi đè Light mỗi frame. Một directional light Euler(43,170,0), intensity1,4, màu(1;0,965;0,92), ambient trung tính/lạnh nâng vùng khuất. Shadow strength0,32, bias0,025/normal bias0,08 với CustomShadowBias để thực sự dùng bias của Light. Cookie512 linear điều biến nắng qua cửa sổ; các khung/hốc thật cũng đổ bóng. Đã bỏ quad nắng phẳng của v002. Một cubemap HDR128 được bake từ kiến trúc đánh dấu ReflectionProbeStatic, đã kiểm tra dữ liệu có hình phòng thật (luminance0,023..1,298), gán Custom mode/refresh ViaScripting để reference tồn tại qua prefab/scene, không render probe mỗi frame. Không thêm hàng loạt đèn, bloom, exposure, DOF hoặc motion blur.

Quality vẫn PC, URP17.6.0. Scene dùng `Gym_PC_RPAsset.asset` là bản riêng của PC_RPAsset, giữ PC_Renderer và SSAO sẵn có (không thêm AO). Shadow distance110 m và atlas4096 thay50 m/2048: camera lùi xa trước đó khiến nhiều vật vượt khoảng đổ bóng cũ. M1ArenaLayout chọn pipeline này trong Play và trả pipeline trước đó khi unload; ProjectSettings/PC_RPAsset gốc không đổi. Khoảng bóng đổ/atlas là các nút có thể hạ để thử máy yếu; chưa có số đo laptop.

Cửa sổ có lỗ mở, jamb/sill dày, mullion và view trời/cây đơn giản bằng texture512×256; đúng chiều, không phải ảnh AI hoặc mảng màu dán lên tường. Có nhịp cột, cửa, banner xanh–cam, backboard và hình khối đèn. Khán đài giữ ngoài sân, có fascia gỗ/kem và đệm navy thấp để giảm mảng xanh lớn, tay vịn/lan can, cầu thang nối xuống sàn. 96 khán giả tĩnh có đầu–thân–tay/chân, nhóm màu/chiều cao/vị trí thay đổi nhẹ; mesh và material được gộp, không có crowd animation.

Camera gameplay: pitch29°, FOV24°, target Y=3,4 m, action envelope3,2 m, margin0,3 m, fill ngang0,98/dọc0,95. Phối cảnh hẹp hơn v002 để giảm cảm giác hộp; không scale sân/nhân vật. Bốn góc sân trong frustum được kiểm tra ở16:9,16:10,4:3; WASD basis và mouse-floor-aim round trip PASS. Sân gần vuông nên không thể có cả bố cục ngang như concept và nhân vật lớn như ảnh minh họa. HUD giữ nguyên: kit góc trái/menu góc phải vẫn che một phần biên gần camera trong Game View; chưa coi mục 'mọi biên hoàn toàn không bị HUD che' là đạt. Muốn giải quyết triệt để cần duyệt một phương án HUD gọn hơn hoặc chấp nhận sân nhỏ hơn trong khung; lượt này không đổi HUD.

| Chi phí hình ảnh | v002 | v003 |
|---|---:|---:|
| Tam giác kiến trúc/sàn/vạch/crowd | 20.100 | 69.504 |
| MeshRenderer | 17 | 21 |
| Material slots / material dùng chung | 19 / 13 | 23 / 17 |
| Collider trang trí | 0 | 0 |
| Render+readback median | 3,52 ms | 3,38 ms |
| Render+readback p95 | 4,80 ms | 3,88 ms |

Điều kiện đo: RTX5060, Direct3D11, Unity Editor6000.6.5f1, PC, render target1280×720, cùng camera29°/24°/target3,4 và scene tĩnh với cùng hai capsule preview. Mỗi bản warm8 lần rồi lấy16 mẫu đồng bộ SubmitRenderRequest + ReadPixels. Đây là wall time gồm CPU/GPU/readback, không phải GPU frame time, FPS Player hoặc trận online. Chênh median−0,14 ms nhỏ hơn dao động mẫu; chưa kết luận v003 nhanh/chậm trong gameplay. Phần tăng rõ là geometry và atlas bóng có4 lần số texel; cần đo trên máy đích.

Kiểm tra cuối: 85 assertion PASS trong Unity Play Mode, full component match/player hiện hành, 2 NetworkManager/NGO+UTP localhost. Có bounds/mặt bật giữ nguyên, LOW/HIGH, gravity sau tường, recovery, utility thực sự sinh, warning và co80/60/40/20%, cubemap sau reload và pipeline thực tế đúng cấu hình. HUD gốc được bind vào snapshot thật để quay; chỉ adapter tọa độ charge badge theo render target của công cụ, không sửa HUD runtime. Đã xem các frame Unity và frame giải mã từ MP4 để đánh giá sàn/cửa sổ/nắng/crowd/bóng/indicator; đối chiếu sàn bật/tắt specular và camera xoay9° xác nhận phản sáng phụ thuộc góc nhìn. Ảnh chẩn đoán không giữ lại. Bài logic không thay đánh giá hình ảnh. Lượt quay sân không audit mesh/weight mỗi frame; recorder ghi meshAuditPerformed=false và dùng JPEG95 để giảm nghẽn CPU, không bỏ qua animation runtime.

Giới hạn: chưa thao tác phím/chuột thật, chưa online hai máy hoặc đo hiệu năng trên laptop/Player; chưa kiểm tra co0%/kết thúc round ở lượt này. Ảnh gần concept hơn nhưng crowd còn đơn giản, nắng/reflection được tiết chế để bóng cherry và LOW vàng/HIGH đỏ đọc được. UnityEditor.Search vẫn có lỗi index khi khởi tạo project kiểm tra riêng; stack không thuộc gameplay và bài Play Mode đã hoàn tất. Đợt polish không tạo build; bản Arena_v003 được tạo riêng sau đó khi người dùng yêu cầu chơi thử.

Quay lại: Stop Play → menu `Dodge & Dislodge/Arena/Restore saved v002 look`; scene backup `Revision_v003/M6bFrontend_v002_Rollback.unity` giữ đúng v002. Chọn `Use saved v003 look` để trở lại v003 mà không dựng lại model. Cả hai menu đã kiểm tra, scene cuối để v003. Dọn project/frame/ảnh/fixture thử tạm, chỉ thay Arena_Gameplay.mp4 và cập nhật CURRENT.md; không giữ báo cáo hoặc bộ preview nhiều góc.

File chính thay đổi: M6bFrontend.unity; folder Revision_v003; GymArenaPolishTools/GymArenaChecks; M1ArenaLayout, M1ToyLook/Settings, M1Prototype/M1CameraControls. M1GameplayTrialCapture chỉ thay công cụ Editor quay video, không đi vào build gameplay. Asset model/rig/clip/material nhân vật và bóng giữ nguyên.

## Vật phẩm hỗ trợ v001

Nguồn chỉnh sửa: `F:\Dodge&Dislodge\DodgeDislodge_Art\Blender\Items\DD_SupportItems_v001.blend`. Ba collection/root DD_Healpack, DD_PowerGlove, DD_GlueGrenade; 11/8/9 phần mesh nguồn riêng, bevel và normals còn chỉnh được. Không armature/physics. Nguồn mới, không sửa Blender nhân vật. Blender MCP kết nối được đầu lượt nhưng ngắt khi khởi tạo scene mới; tạo/lưu/export cuối bằng Blender5.2.2 chạy nền.

Export: `Art/Exports/Items/DD_Healpack_v001.fbx`, `DD_PowerGlove_v001.fbx`, `DD_GlueGrenade_v001.fbx` và `DD_Items_Palette_v001.png`. Art ở đây là `F:\Dodge&Dislodge\DodgeDislodge_Art`. Mỗi FBX chỉ có một mesh/material, loại camera/đèn studio của nguồn. Geometry/transform đã evaluate/apply trước export. Blender Z lên, mặt trước −Y; mesh Unity Y lên, mặt trước −Z đã kiểm tra dưới camera thật. Prefab rotation identity/scale1; pivot giữa chân đế, Ymin0. Chưa cần skeleton hoặc animation.

| Model | Tri mesh gốc / sau modifier Blender | Tri Unity | Vertex Unity | Kích thước Unity X × Y × Z (m) |
|---|---:|---:|---:|---|
| Healpack | 452 / 2.196 | 2.106 | 2.863 | 0,680 × 0,650 × 0,3345 |
| Power Glove | 2.064 / 2.416 | 2.352 | 4.318 | 0,542 × 0,751 × 0,468 |
| Glue Grenade | 1.832 / 2.512 | 2.474 | 4.663 | 0,5516 × 0,756 × 0,546 |

Số liệu Unity lấy từ index/vertex buffer sau FBX import; không coi chênh lệch với mesh evaluate trong Blender là một lượt tối ưu riêng. Mỗi món đúng1 MeshRenderer,1 submesh,1 material,1 UV channel. UV các phần được thống nhất PaletteUV trước khi gộp; đã sửa lỗi channel thứ hai làm một số phần lấy nhầm ô màu. Glove stripe nằm trên UV của khối găng, không dùng mặt chồng gây nhấp nháy. Mặt biểu tượng hướng về camera, không quay lưng như bản import đầu.

Unity: `Assets/Art/Items/Support_v001/` chứa FBX, texture và3 material URP/Lit (Metallic0, Smoothness Heal/Glue0,43, Glove0,36; nhận/đổ bóng và reflection sẵn có). Texture chung128×128 sRGB RGB24,8 mip, bilinear/clamp, không nén; chỉ palette màu, không bake sáng/AO/vân da. Profiler.GetRuntimeMemorySizeLong(texture) trong Editor =153.843 byte gồm overhead, không phải phép đo GPU/FPS. Không thêm đèn/shader/VFX hay đổi ánh sáng sân. Màu đỏ/kem, xanh biển/navy và xanh lá tách bạch trên sàn; đã xem ảnh chẩn đoán Unity cận và gần viền coral, sau đó xóa ảnh.

Prefab đang dùng: `Assets/Resources/SupportItems/DD_Healpack.prefab`, `DD_PowerGlove.prefab`, `DD_GlueGrenade.prefab`. `M4bPrototype.Render` giữ root logic tại d.Position; `M4bPickupVisual.Attach` tạo một visual child, đáy cách sàn0,012 m, không bob/rotate hoặc scale tự động. Prefab được cache một lần, không tạo material mỗi frame. Không dùng renderer bounds cho query. PickupRange1,2 m/ItemRadius0,25 m, hai slotQ/E, cap3 món mỗi nửa sân giữ nguyên; không collider/Rigidbody/NetworkObject trong model.

Luật hiện hành giữ nguyên: spawn mỗi20 Playing giây, đồ tự sinh sống30 giây/đồ drop15 giây; F ưu tiên bóng hợp lệ rồi utility gần nhất trên nửa sân; Heal dùng2,5 giây/+1HP, Glove chờ lần ném được chấp nhận và vẫn full charge0,5 giây/tốc độ×1,3, Glue xác nhận đặt trên sân đối phương với zone/radius/thời hạn cũ. Model không được gắn thay tay/cầm dùng trên nhân vật. Q/E và hiệu ứng zone/HUD cũ giữ nguyên. Không sửa M4bRules/State/Snapshot, authority/RPC/schema/recovery, gameplay nhân vật, bóng hoặc sân.

Kiểm tra cuối: 567 assertion PASS trên player/M6b thật qua2 peer NGO/UTP localhost, cùng renderer sản xuất. Có spawn cả3 loại trên2 nửa, một renderer/ID/đúng material/đáy sàn, nhặt Q/E, đầy slot không mất món thứ ba, heal tiêu hao đúng slot, glove speed28,6 m/s với charge0,5s và bị tiêu hao đúng lúc ném, glue tạo zone đúng luật, peer nhặt/dùng, pause heartbeat/resume, hit/ragdoll/recovery sang body generation mới. Khôi phục snapshot được kiểm tra serialization đầy đủ và gọi renderer từ snapshot nhận được, lặp rebuild không sinh bản sao; reset vòng dọn model cũ. M4bRegressionChecks.RunPriority cũng PASS. Fixture đã sửa riêng việc giữ token heal-stop khi teleport test, không sửa luồng input của người chơi. Đã xem các frame Unity và frame giải mã từ MP4; assertion trạng thái không thay đánh giá hình ảnh.

Giới hạn: spawn fixture đầu và thao tác là scripted, chỉ có phần wave cuối dùng bộ định thời spawn sản xuất. Peer thứ hai là NetworkManager trong cùng tiến trình; không phải hai cửa sổ/hai máy Cloud/Relay. Chưa thử phím thật hoặc một lần mất mạng/rejoin thật trong lượt này. Icon nhỏ ở camera toàn sân là giới hạn độ phân giải, nhưng màu/silhouette và dấu cộng/giọt keo đọc được trong video; cần người dùng duyệt thiết kế. Không tạo build theo yêu cầu, build Arena_v003 trước đó giữ nguyên và chưa có SupportItems v001. Chạy scene M6bFrontend trong Editor sau khi Unity import xong. Chỉ giữ `SupportItems_Gameplay.mp4` mới; nguồn/export/asset hợp lệ được giữ, các ảnh/frame/project kiểm tra tạm đã dọn.

File chính: M4bPrototype.cs, M4bPickupVisual.cs; Assets/Art/Items và Resources/SupportItems; SupportItemsTools/SupportItemsNativeChecks, các nhánh fixture Editor của M1MaleGameplayChecks. Không chỉnh scene/player prefab để thay utility, vì nhánh utility presentation hiện hành đọc Resources trực tiếp theo Kind.

## Heal animation v002 — 2026-10-25

Player M6bFrontend hiện dùng ba clip chung nam/nữ trong cùng PlayableGraph. Giữ quỳ một gối, đặt/mở healpack, thân/chân và tổng thể Enter/Exit. Chỉ chỉnh các kênh tay để nối vòng quấn mới. Không đổi model, weight, rest pose, collider, thời gian 2,5 giây, +1HP, điều kiện nhận/hủy hay tiêu hao item.

Nguồn hiện hành: `Art/Blender/DD_RoundAthlete_Male_Rig_v018_HealWrap.blend`; Art = `F:\Dodge&Dislodge\DodgeDislodge_Art`. Ba Action `Heal_Enter_v002` 1–37, `Heal_Loop_v002` 1–49, `Heal_Exit_v002` 1–25 ở 60 fps. V017 còn nguyên; đối chiếu xác nhận toàn bộ 46 Action cũ, mesh/weight/material và rest skeleton không đổi. Skeleton vẫn 20 bone. Nguồn nữ v002 và prop `Items/DD_Healpack_Use_v001.blend` giữ nguyên.

Xuất bằng `Art/Blender/Tools/export_heal_pose_data.py`, tự chọn bộ v002 khi có đủ ba Action. Dữ liệu và clip bàn giao trong `Art/Exports/Shared_Heal_v002/`. Runtime ở `Assets/Art/Characters/Shared/Animations/Heal/`: `HealPoseData_v002.json`, `Heal_Enter.anim`, `Heal_Loop.anim`, `Heal_Exit.anim`; thời lượng 0,60 / 0,80 / 0,40 giây, giữ GUID clip chung. Menu `Dodge & Dislodge/Heal/Import shared clips and use prop` bake delta pose lên bind axes thật; không sửa rest để bù FBX. Bộ export v001 vẫn giữ làm đối chứng.

Nguyên nhân và sửa:

- V001 chỉ có vòng dịch chuyển nhỏ và lớp clearance có thể đổi hướng bàn tay sau khi giải khớp. Khi cầm bóng, grip tay phải còn ghi đè động tác; nhánh cũ chỉ xoay cuff bằng tay trái. V002 bỏ nhánh xoay đó, giữ loop đã dựng ở trọng số đầy đủ, chỉ dùng clearance khi blend. Cẳng tay trái ổn định, hơi nghiêng khoảng 12° so với ngang; cổ tay trái nối theo cẳng tay. Tâm lòng bàn tay phải đi quanh vùng cuff với bán kính thử 0,15 m, qua đủ trên/trước/dưới/sau. Vai và khuỷu phối hợp, không xoắn cẳng tay 360°, không kéo dài xương. Đưa vùng quấn ra trước để có khoảng luồn sau bàn tay. Exit có nối mềm 0,10 giây từ pose tay đang thực sự hiển thị.
- `M0dArena` chỉ tắt renderer bóng/shadow khi snapshot hiện hành xác nhận đúng người giữ, body, phase và heal hợp lệ. Bóng tự do/bay hoặc của người khác vẫn hiển thị. Không drop/despawn, không sửa ownership/timer/va chạm, không tắt root gameplay/network. Hai tay dùng cùng loop khi có bóng. Grip blend trở lại trong phần kết thúc/hủy; renderer chỉ hiện khi handoff đã hết, dựa trên quyền giữ hiện tại. Không lưu quyền giữ cũ để khôi phục sau respawn.
- Thay ba dấu cộng trắng bằng vòng xanh rỗng sát sàn và tám dấu cộng xanh bay lên. Hiệu ứng chỉ phát khi đã quan sát đúng heal token, HP +1, item tiêu hao và reason xác nhận hoàn tất; token đã phát được ghi nhớ trong scope để tránh phát lại. Không suy thành công từ clip/progress hoặc HP riêng lẻ. Pause đóng băng animation và VFX; reset body/phase/disable dọn prop, cuff và VFX.

Thông số trong `Assets/Resources/HealVisualSettings.asset`: Enter 0,6 s, Exit 0,4 s, cancel blend 0,1 s; prop scale 0,70 và offset (-0,63; 0,012; 0,52) m giữ nguyên. Mới: SuccessSeconds 1,0 s (0,8–1,2), SuccessPlusCount 8 (6–10), SuccessColor RGBA (0,16; 0,9; 0,3; 0,72), ring radius 0,68 m, floor lift 0,018 m, rise 0,70 m. Vòng nở nhẹ rồi fade, dấu cộng có stagger/độ cao/kích thước lệch nhẹ. Không light/collider/Rigidbody hoặc khóa input theo VFX.

Pool được tạo một lần mỗi presenter và dùng lại. Use prop vẫn 2.290 tri/2 renderer, cuff 160 tri; ring 384 tri/1 renderer, 8 plus dùng chung mesh 24 tri và material xanh URP trong `Assets/Art/Items/HealUse_v001/`. Shader `Assets/Shaders/HealSuccess.shader` có depth test và alpha blending; fade bằng MaterialPropertyBlock, không tạo mesh/material/object mỗi frame. Không đo FPS hay kết luận chi phí GPU từ lần kiểm tra này.

Kiểm tra cuối: 125 assertion PASS trên player/scene thật trong Unity Play Mode, hai NetworkManager NGO/UTP localhost, scripted input và Auth/Lobby fixture. Nam/nữ: hoàn tất tay không và giữ bóng; hai peer cùng ẩn bóng, thả grip và khôi phục đúng; hủy khi di chuyển, thử lại; bóng tự do và bóng người khác không bị ẩn; rebind presenter từ snapshot đang heal và đã hoàn tất không phát lại; HP đầy/jump/dash bị từ chối; pause/resume cả progress và VFX xanh; crouch/crouch-held giữ collider; hit thật → ragdoll → recover/body mới; phase end dọn prop. M4b regression offline cũng PASS. Hash đối chiếu xác nhận các file luật heal/movement/ball và scene không đổi trong lượt này.

Đã xem ảnh Unity cận tại bốn phần vòng quấn và nam/nữ/giữ bóng, sau đó dọn ảnh. Đo palm trên đường chạy thật xác nhận đủ bốn phía và không giao vùng đại diện thân đã cộng margin 0,055 m tại các mẫu loop. Kiểm tra BVH mesh Blender nam ở 25 mẫu vòng quấn không còn cặp tam giác giao giữa bàn tay phải với bàn tay/cẳng tay trái; đây không phải chứng minh toàn bộ mesh nữ và mọi frame blend tuyệt đối không giao. Loop không kéo giãn xương; sai số tầm với nguồn dưới 0,000001 m.

Chỉ thay `Previews/Current/Gameplay/Heal_Gameplay.mp4`: hình Unity thật, camera gameplay, tốc độ thật, 24,125 giây, H.264 1280×720/24 fps; chọn các lượt nam/nữ, giữ bóng, hủy và hit/recover. Khung hình ghép theo timestamp gần nhất, không nội suy động tác. Clip cận v001 cũ giữ nguyên theo yêu cầu trước và đã đánh dấu cũ. Không tạo build hoặc báo cáo mới. Build Heal_v001 chưa chứa v002; mở M6bFrontend trong Editor, đợi import xong rồi Play lại để graph nhận clip mới.

Giới hạn: chưa thao tác phím thật, chưa hai cửa sổ Player hoặc online Cloud/Relay hai máy; rebind presenter không thay cho mất mạng/reconnect thật. Camera toàn sân hạn chế quan sát tiếp xúc nhỏ; vẫn cần người dùng duyệt cảm giác quấn. Không dùng scripted PASS thay cho duyệt hình ảnh. Lỗi index của Editor.Search lúc khởi động project tạm nằm ngoài gameplay.

File sửa chính: `M1CharacterHealVisual.cs`, `M1CharacterThrowVisual.cs`, `M1HealVisualSettings.cs`, `M0dArena.cs`; `HealAnimationTools.cs`, `HealNativeChecks.cs`; shader/material/ring/plus, resource và bộ clip chung nêu trên. Các sửa có sẵn ngoài phạm vi được giữ. Dữ liệu/frame/project thử tạm được dọn sau khi bàn giao.

## Glue throw / puddle v001 — 2026-10-25

M6bFrontend hiện có luồng ngắm → ném → bay → đáp → keo trắng. Đây là thay đổi logic có chủ đích: `PlaceGlue` hợp lệ tiêu hao đúng item một lần và giữ một slot vùng ở trạng thái chờ; **chưa làm chậm trước khi đáp**. Authority lấy điểm phóng tại mốc nhả, lưu Start/Aim/Center/ReleaseAt/ImpactAt/ArcHeight/FlightSeconds; cả đường đỏ và bom dùng `M4bGlueTrajectory.Evaluate = Lerp(start,end,t) + up*4*h*t*(1-t)`. Không Animation Event quyết định gameplay, không Rigidbody/collider/NetworkObject mới cho bom. Bom đã nhả không bị hủy khi người ném bị hit; đích không chạy theo chuột sau xác nhận. Không đổi tốc độ, damage, vật lý bóng, rig hoặc hitbox nhân vật.

Cấu hình trajectory trong `Assets/M4b/UtilitySettings.asset` (M4bSettings, các trường mới lấy mặc định của script khi asset chưa serialize): nhả sau 0,18 s; h = clamp(0,7 + 0,10 × khoảng cách 3D, 0,1, 2,4) m **trên dây cung nối hai điểm**; thời gian bay = clamp(khoảng cách / 15, 0,45, 1,60) s. Các giá trị được Capture vào snapshot authority, không để mỗi peer tự chọn. Giữ radius 2 m, lifetime 5 s tính từ ImpactAt, speed multiplier 0,5, gate jump/dash và giới hạn chọn sàn đối phương hiện có. Co sân không lái bom; hiệu lực vẫn là giao của vòng tròn với sàn còn hợp lệ, shader cắt puddle theo cùng half bounds. Reset/end xóa cả flight chờ và vùng keo cũ.

Nguồn mới: `Art/Blender/DD_RoundAthlete_Male_Rig_v019_Glue.blend`; Art = `F:\Dodge&Dislodge\DodgeDislodge_Art`. `Glue_Aim_v001` frame 1–2 và `Glue_Throw_v001` frame 1–37, 60 fps. Đối chiếu hash xác nhận 49 Action cũ, 121 mesh nguồn/weight và rest skeleton không đổi; tổng 51 Action, vẫn 20 bone. Giữ nguồn nam v018 và nữ v002. Tool tái tạo trên v018: `Art/Blender/Tools/build_glue_clips.py` với `--output` và `--blend` đích mới. Pose data + hai `.anim` trong `Art/Exports/Shared_Glue_v001/`; bản runtime ở `Assets/Art/Characters/Shared/Animations/Glue/`. `GlueAnimationTools.Prepare` chuyển pose delta lên bind axes thực tế, cùng cách bake heal; không cần FBX mới cho geometry.

`M1CharacterGlueVisual` thêm layer mask hai tay vào graph hiện hành, dùng chung cho nam/nữ. Điểm tâm bom đứng ở offset local (0,57; 1,48; 0,50) m; hạ Y theo 0,57 × SmoothStep(crouch progress), khớp độ hạ thân của clip crouch đã duyệt. Pin lòng bàn tay khi đang cầm, không kéo dài xương. Crouch đã bắt được lỗi offset thử hạ quá ít; bản cuối sửa điểm cầm/phóng dùng chung thay vì scale tay hoặc collider. Tay trả grip sau phần throw/follow-through, không chờ hết flight. M0dArena hợp nhất lý do ẩn renderer heal/glue, kiểm tra holder/body hiện tại mỗi frame; không drop bóng, reset timer hay tắt object gameplay. Biểu cảm nhường tay cho động tác glue. Ngắm dùng aim đã đồng bộ của movement, không lấy chuột của máy xem peer.

`M4bPrototype` giữ Q/E, chuột trái xác nhận, phải/Esc hủy. Vòng chọn đỏ radius 2 m, invalid đỏ tối/nhạt; đường parabol 0,05 m, alpha 0,35→0,70. Chỉ view điều khiển cục bộ tạo vòng/đường, không RPC target mỗi frame. `M4bGluePreviewLate` cập nhật sau pose nhân vật để đầu đường bám prop. Vị trí chuột ra ngoài vùng đọc hợp lệ không reset hướng về gốc tọa độ. Pose ngắm được đồng bộ bằng trạng thái utility; bom bay/puddle hiển thị công khai từ snapshot.

Presentation chỉnh trong `Resources/GlueVisualSettings.asset`: prop scale 0,42 (cao khoảng 0,318 m), blend 0,12 s, floor lift 0,018 m, splash 0,36 s, fade 0,18 s. Puddle trắng sữa phủ bên trong, alpha khoảng 0,63, mép mềm lệch tối đa 3,4% radius; shader `GlueMilk` có độ sáng mềm/gợn rất nhẹ theo clock gameplay, depth test, không realtime light. Mesh puddle 480 tam giác, sáu giọt dùng chung mesh 48 tam giác; prop dùng nguyên model 2.474 tam giác/1 renderer/1 material. Pool tối đa 16 slot, tạo lười và dùng lại, không tạo mesh/material mỗi frame. Chưa đo GPU/FPS; không coi số tam giác là kết luận hiệu năng.

Kiểm tra cuối: **97 assertion PASS** trên player M6b thật trong Unity Play Mode, hai NetworkManager NGO/UTP localhost với Auth/Lobby fixture; thêm `M4bRegressionChecks.Run` đầy đủ PASS. Nam/nữ đứng và crouch, đi khi ngắm, đổi mục tiêu, hủy, từ chối sàn sai giữ item, nhiều khoảng cách, nhả/đáp, no slow trước impact, đi ra và trở vào vùng, held ball cả hai giới và hai peer, không ẩn bóng của người khác, pause clock trong flight, rebind snapshot đã đáp không phát lại splash. Một quả LOW thực tế hit người ném trong lúc grenade đang bay: grenade tiếp tục qua collider thử đặt giữa đường, tới đúng đích và kích hoạt; recovery/body mới không còn prop cũ. Round end và shrink được kiểm tra bằng snapshot fixture, không phải một hiệp online co sân hoàn chỉnh. Circle/dash/jump/slow giữ theo regression hiện có.

Video duy nhất mới: `Art/Previews/Current/Gameplay/Glue_Gameplay.mp4`, H.264 1280×720/24 fps, 18,875 s, camera gameplay, tốc độ thật. Có ngắm/đổi vùng/hủy, đường đỏ, ném/đáp, vùng trắng, đi ra/vào và giữ bóng nam/nữ. Ghép theo timestamp gần nhất; không dùng AI hoặc slow motion. Đã xem frame Unity chẩn đoán crouch/grip và giải mã MP4; xóa ảnh/project/frame tạm khi bàn giao. Nguồn, clip và tool hợp lệ giữ lại.

Giới hạn: thao tác là scripted; vòng/đường preview nhận tọa độ fixture qua renderer sản xuất, **chưa kiểm tra chuột/phím thật**, chưa hai cửa sổ Player hay online hai máy/Cloud/Relay, chưa reconnect mạng thật. Snapshot/rebind không thay thế kiểm tra reconnect. Camera toàn sân khiến bàn tay và giọt nhỏ khó xem; cảm giác ném vẫn cần người dùng duyệt. Không bảo đảm mạng có latency cao không có sai khác rất nhỏ giữa tay presentation và mốc phóng authority; lượt localhost kiểm tra điểm đứng/crouch trong tolerance 4,5 cm. Lỗi index Editor.Search lúc mở project tạm không thuộc gameplay. Không tạo build mới; build Heal_v001 cũ chưa chứa glue và schema snapshot mới. Hai peer thử phải dùng cùng mã mới. Stop Play, đợi import xong và chạy lại M6bFrontend trong Editor.

File chính: M4bSnapshot/Rules/Settings/Prototype, M4bGlueTrajectory/Visual/VisualSettings/PreviewLate; M1CharacterGlueVisual/Visual/ThrowVisual/ArmClearance/Expressions/Movement, M0dArena; GlueMilk shader + shared Glue assets/resource; GlueAnimationTools/GlueNativeChecks và nhánh fixture M1MaleGameplayChecks/M4bRegressionChecks/M1GameplayTrialCapture. Giữ các thay đổi có sẵn ngoài phạm vi. Không thêm build hoặc báo cáo riêng.

## Worn glove / fireball v001 — 2026-10-26 (đối chiếu; hình ảnh thay bằng v002 bên dưới)

M6bFrontend hiện có găng boxing xanh đeo Hand.R theo buff M4bPeer.Glove, dùng chung nam/nữ và visual ragdoll. Dùng nguyên `Resources/SupportItems/DD_PowerGlove.prefab`, geometry/texture nguồn `Art/Blender/Items/DD_SupportItems_v001.blend` và export PowerGlove v001; không sửa model/rig/animation. `M1WornGlove` tạo một prop dùng lại, lọc riêng các tam giác bàn tay phải có weight trội >0,7 trong bản sao mesh runtime; giữ vertex/bindpose/weight/blendshape, không tắt renderer thân/cánh tay. Cache bỏ qua mesh tóc không chứa palm, hoàn trả mesh trước lớp biểu cảm và khi dispose. M3 visual có găng riêng theo snapshot hiện hành, dọn khi body/model kết thúc; buff vẫn theo luật hiện có, không có timer hiển thị riêng. Không đổi thời hạn hay tiêu hao găng.

Cấu hình `Assets/Resources/GloveVisualSettings.asset`: scale 0,30 (cao khoảng 0,225 m), local position Hand.R (0; -0,055; 0), Euler (0;0;0). Điểm tiếp xúc bóng trong Hand.R = (-0,065; 0,14; -0,02); grip không găng giữ bản cũ. Keo có support từ lòng tay (0; 0,16; 0,035), thêm offset vào tâm phóng theo aim (0; 0,05; 0,025) m khi đeo găng. `M4bGlueTrajectory.Start` dùng cùng offset cho authority, preview và prop; không đổi target, arc/time, bỏ qua va chạm hay thời điểm tạo keo. Không đổi điểm phóng LOW/HIGH. Heal dùng nguyên clip và quỹ đạo quấn; găng bám tay, cơ chế ẩn bóng heal/glue giữ nguyên.

Ngưỡng trong M0dBallSettings (`Assets/M0d/BallSettings.asset` gắn ở arena; các trường mới có mặc định trong script): **FireLaunchSpeed 27 m/s**. Source BallLoopSettings hiện min12/max22 m/s, glove ×1,3 → 15,6–28,6 m/s; 27 tương đương charge chuẩn hóa (27/1,3−12)/10 ≈ 87,69%, tức 0,43846 s với full glove0,5 s. Ném thường tối đa22 không cháy. M2BallRules quyết định bằng độ lớn velocity cuối khi authority chấp nhận, sau boost; snapshot thêm FireActive và FireStillSince. Không dùng charge% hoặc delta vị trí renderer để bật lửa. Cờ chỉ có thể tắt trong cùng shot, không xét lại ngưỡng khi gravity làm tốc độ tăng.

M0dBallRules tắt cờ tại contact Wall/Player thực sự của mô phỏng; Hit trực tiếp cũng dọn cờ. Chạm Floor, HasTouchedFloor hoặc mất CanDamage **không tắt**. M2 sleep/rest đã có đặt velocity0 thì tắt ngay. Fallback chỉ xét Grounded với tốc độ ≤FireStopSpeed0,01 m/s liên tục FireStopSeconds0,12 s theo SimulatedSeconds; FireStillSince được serialize để restore/takeover không đoán lại thời gian. Đây chỉ là quyết định VFX, không đặt velocity, không thay physics/damage. Pickup/recall/reset/Stop/end phase dọn hiệu ứng; shot mới khởi tạo lại. Hai peer phải dùng cùng schema mới; build Glue_v001 trước lượt này chưa chứa các trường này.

`M0dFireballVisual` dùng một ParticleSystem pool mỗi arena view, tối đa32 billboard, chung `Resources/FireballSoft.mat` và shader `FireSoft`. Cam–vàng, alpha mềm, lifetime0,16–0,26 s, size0,12–0,23 m, phát65/s sát sau bóng; simulationSpace Local để đuôi ngắn thay vì để lại hạt cách xa trên sân. Clock gameplay điều khiển Simulate/Pause; khi off dừng/clear ngay, reset theo ShotId/ResetGeneration. Trail LOW/HIGH cũ chỉ bị ẩn khi FireActive để không có vạch tím xuyên lửa. Không collider/Rigidbody/light, không tạo object/material mỗi frame. Găng thêm1 renderer/1 material dùng chung, 2.352 tri từ model cũ; không đo FPS/GPU trong lượt này.

Kiểm tra: 50 assertion PASS trên player M6b thật trong Unity Play Mode và hai NetworkManager NGO/UTP localhost; lượt grip bổ sung21 assertion PASS (có setup dùng lại). Ném thường full22 m/s, glove0,43s→26,78 không cháy, 0,45s→27,3 cháy, HIGH glove full28,6 cháy; buff vẫn tiêu hao dưới ngưỡng. Có particle thật, peer nhận shot đang cháy; LOW chạm sàn vẫn cháy, wall/LOW hit nhân vật tắt và không bật lại. Pause giữ clock/count particle; găng giữ theo buff qua hit/ragdoll/recovery; nam/nữ cầm bóng/keo đạt tầm với và tâm grenade khớp điểm phóng trong tolerance6 cm trên mẫu đứng. Heal nữ đeo găng vào loop đúng clip/ẩn bóng; `HealAnimationTools.Validate` và `M4bRegressionChecks.Run` đầy đủ PASS. Rest0 và tiny grounded0,005 m/s được kiểm tra riêng; renderer dựng từ snapshot đã tắt dù velocity100 không tự cháy lại. Đã xem ảnh Unity grip/heal/keo và ảnh lửa, giải mã MP4. Sửa lỗi resource găng không gắn script, null match lúc rời trận, và particle world-space bị kéo quá xa; dữ liệu tạm không bàn giao.

Chỉ thêm `Art/Previews/Current/Gameplay/Glove_Fireball_Gameplay.mp4`: Unity camera gameplay thật, 1280×720 H.264/24 fps, 20,333 s, tốc độ thật theo timestamp; có dưới/trên ngưỡng, sàn/tường/nhân vật, heal/keo và recovery. Không dùng AI hay video nhiều góc. Không tạo build mới. Stop Play, đợi import rồi chạy M6bFrontend; build test Glue_v001 trước đó vẫn nguyên và chưa có găng/lửa.

Giới hạn: scripted input, Auth/Lobby fixture, hai NetworkManager cùng tiến trình; chưa thao tác phím/chuột thật, hai cửa sổ Player hay online hai máy/Relay, chưa reconnect/takeover mạng thật. Reconstruct renderer từ snapshot không thay cho reconnect. Ragdoll/recovery găng đã kiểm tra cả nam và nữ; grip bóng/keo đứng và crouch đã kiểm tra cả hai. Chưa toàn bộ ma trận transition locomotion/jump/dash/charge khi đeo găng. Chưa kiểm tra lại toàn bộ các animation đã duyệt; camera toàn sân làm găng/lửa nhỏ, cần người dùng duyệt độ rõ. Lỗi Editor.Search index lúc khởi tạo project kiểm tra vẫn là lỗi ngoài gameplay đã gặp trước.

File chính: M1WornGlove/M1GloveVisualSettings, M1CharacterVisual/ThrowVisual/GlueVisual, M3ModelVisual/M3State; M4bGlueTrajectory/Rules/Prototype; M0dBallSnapshot/Settings/Rules/Arena/FireballVisual, M2BallRules; GloveFireTools/NativeChecks và fixture M1MaleGameplayChecks/GlueNativeChecks; resource/material/shader mới. Mesh/clip nguồn cũ và các thay đổi có sẵn giữ nguyên.

## Worn glove / comet fireball v002 — 2026-10-26

Bản hiện hành trong M6bFrontend dùng găng đeo v002 và đuôi lửa nhiều lớp. Giữ nguồn pickup/Blender/FBX SupportItems v001, mesh nhân vật, rig/weight, animation và camera. Hash trước/sau 10 file ball rules/settings/snapshot, M2BallRules, utility rules/trajectory, heal/throw/glue visual và scene M6bFrontend không đổi trong lượt này. Không đổi ngưỡng lửa 27 m/s, tiêu hao buff, vật lý/hitbox/damage hoặc điểm phóng LOW/HIGH.

Nguyên nhân xác minh: v001 có FireActive và phát/render particle đúng, không phải lỗi ngưỡng hoặc shader bị mất. Nhưng hạt mềm 0,12–0,23 m đi cùng emitter local-space, alpha thấp, màu cam/vàng trộn nhau; không có hình đuôi riêng trên đường đã bay. Camera toàn sân làm chúng giống đốm nhỏ quanh bóng. Găng cũ dùng nguyên mesh pickup scale 0,30 nên nắm tay nhỏ; không phải xương bàn tay bị scale sai.

Găng mới: `Assets/Art/Items/GloveWorn_v002/`, gồm `DD_WornGlove_v002.prefab`, `PaddedFist.asset`, `WornBlue.mat`, `WornPalette.png` 128×128. `GloveFireTools.Prepare` sinh mesh riêng từ pickup: nắm tay/ngón cái tối đa **1,8 lần X/Z**, phần trên cổ tăng Y tối đa 1,55 lần, chuyển mềm vùng model Y 0,20–0,38. Cổ thấp giữ nguyên; không scale bone/toàn nhân vật. Giữ normals mượt của nguồn thay vì tính lại tại seam. Vẫn **2.352 tam giác, 1 renderer, 1 material URP/Lit**, smoothness 0,42, xanh rõ/cổ navy/điểm trắng. Bounds model khoảng (0,98; 1,05; 0,84), kích thước đeo scale 0,30 khoảng **0,294 × 0,315 × 0,252 m**; không phải hitbox. Không subdivision; pickup và Blender/FBX nguồn không đổi, biến thể tái tạo bằng tool.

`Resources/GloveVisualSettings.asset` chọn prefab mới, giữ scale 0,30, local position Hand.R (0; −0,055; 0), Euler 0. BallContact mới **(−0,12; 0,19; −0,02)** trong Hand.R; GlueSupport **(0; 0,21; 0,055)**; GlueLaunchOffset theo aim **(0; 0,10; 0,045) m**. Grip tay không giữ cũ. Authority/preview/prop keo cùng đọc cấu hình hiện có, không thêm điểm nhả riêng cho clip, không đổi target/arc/time. Heal giữ clip, quỹ đạo và cơ chế tạm ẩn bóng.

`M0dFireballVisual` lưu tối đa 160 vị trí **bóng presentation thực tế**, lấy mẫu theo khoảng cách; đuôi chỉ dài tới đường đã quan sát, không dựng đủ chiều dài giả ngay lúc phóng. LOW nảy/lăn dùng lịch sử 3D. `LengthDiameters=5` (~2,10 m với bóng đường kính 0,42 m), `WidthDiameters=1,7` (~0,714 m danh định trước taper/profile). Ribbon hướng mặt camera có múi mềm/hai nhánh cuối, ba lớp đỏ cam/cam/vàng kem có chiều dài tương đối 1/0,82/0,46; biến thiên nhẹ theo clock gameplay. Pool **246 vertex / 236 tam giác / 1 submesh / 1 renderer**, chung `Resources/FireCometLayers.mat` và shader URP `FireCometLayers`; depth test bình thường, không đổ/nhận shadow.

Tàn lửa world-space: tối đa **16 hạt**, phát 15/s, lifetime 0,14–0,195 s, size 0,13–0,195 m, giảm dần rồi tắt; vận tốc tương đối lùi so với bóng và lệch nhẹ. Chung `FireballSoft.mat`, không khói/đèn thật, không tiêu thụ Unity Random dùng chung. Tổng tối đa 2 renderer/2 material, 236 tam giác ribbon + 32 billboard. Không object/material mới mỗi frame. Wall/player/rest/reset/off clear path và particle ngay; ShotId/ResetGeneration/clock rollback khởi tạo lại, pause không tiến hiệu ứng. Không thêm RPC/NetworkObject hoặc trạng thái gameplay mới trong v002.

Đo CPU cùng tiến trình Editor Unity 6000.6.5f1, Ryzen 5 5600X, RTX 5060: replay 60 Hz, 27 m/s, radius 0,21 m, warmup 60 mẫu, median 3 lượt × 600 lần Draw. Đối chiếu particle v001 **0,002357 ms/lần**, v002 **0,063232 ms/lần**, tăng khoảng 0,0609 ms cho cập nhật path/mesh. Đây là CPU update microbenchmark **loại rendering/capture/GPU**, không phải tổng frame time/FPS hay kết luận hiệu năng laptop. Overdraw tăng do các lớp; chưa đo GPU/Player. `FireLookBenchmark` giữ reference v001 trong Editor để tái đo; benchmark/warm shader chạy trước kết nối, không thay lease/heartbeat.

Kiểm tra Unity Play Mode trên player/adapter M6b thật: native **62 assertion PASS**, bổ sung grip/motion **26 assertion PASS** (mỗi bộ có setup riêng), hai NetworkManager NGO/UTP localhost với Auth/Lobby fixture. Normal full22 m/s và glove26,78 không cháy; glove27,3 và HIGH28,6 cháy; ngang/chéo/gần hướng camera; LOW chạm sàn còn chạy vẫn cháy, wall/player tắt không relight, rest0 và grounded0,005 m/s đủ thời gian tắt, dựng từ snapshot đã tắt không tự cháy. Owner/reader cùng cờ; pause giữ clock/count, reset shot không kéo path cũ. Nam/nữ chạy có bóng, charge, crouch, cầm keo và ragdoll/recovery giữ găng; tầm với đứng/crouch <0,10 m, tâm grenade/điểm nhả <0,06 m. Audit male charge: reach error tối đa <0,000001 m, contact gap khoảng 0,024 m theo grip đã có. Heal nữ đeo găng vào loop/ẩn bóng đúng; heal validation và utility regression PASS.

Video hiện hành: `Art/Previews/Current/Gameplay/Glove_Fireball_Gameplay.mp4`, Unity camera gameplay 1280×720 H.264/24 fps, **32,875 giây**, tốc độ thật theo timestamp: găng, ném dưới/trên ngưỡng, đuôi/lõi, sàn/tường/player, heal/keo và motion nam/nữ. Chỉ thay video này, không tạo build/bộ góc cận/báo cáo riêng. Build Glue_v001 cũ giữ nguyên, chưa chứa găng/fire; Stop Play, đợi import rồi chạy M6bFrontend từ mã hiện hành để thử.

Giới hạn: **scripted Play Mode/loopback cùng tiến trình**, chưa phím/chuột thật, hai cửa sổ Player, Cloud/Relay/online hai máy hoặc reconnect thật. Peer xác minh cờ/vòng đời; video là camera owner. Đã xem ảnh Unity thực tế; camera toàn sân vẫn hạn chế tiếp xúc nhỏ. Chưa đo giao mesh mọi frame/transition locomotion/jump/dash/heal của cả hai giới; không coi PASS reach/logic là bằng chứng toàn bộ animation không xuyên. Path chỉ có các frame presentation nhận được, không tái tạo điểm bay chưa thấy khi gián đoạn. Chưa đo GPU/laptop.

File sửa riêng v002: `M0dFireballVisual.cs`, `FireCometLayers.shader` + material; GloveWorn_v002 + `GloveVisualSettings.asset`; `GloveFireTools.cs`, `GloveFireNativeChecks.cs`, `FireLookBenchmark.cs`, nhánh warmup trong `M1MaleGameplayChecks.cs`; CURRENT và video. Thay đổi v001/có sẵn khác giữ nguyên. Revert găng bằng prefab `Resources/SupportItems/DD_PowerGlove` và offset trong phần v001; không chạy Prepare v002 sau revert. Lửa cũ có reference Editor trong FireLookBenchmark; phục hồi presentation v001 nếu cần, không rollback rules/snapshot. Đã giải mã/xem frame MP4, đối chiếu hash file giao và dọn toàn bộ project/frame/ảnh/video thử tạm `_glove_look_v002`; chỉ giữ video bàn giao và source/tool hợp lệ.

## Quy ước đã chốt và vấn đề còn mở

- Root gameplay ở chân; collider đứng cao `1,8 m`, crouch `0,8 m`. Cosmetic không tham gia hitbox.
- HIGH/LOW, damage, authority, snapshot và ragdoll giữ theo source hiện hành. Crouch không được miễn HIGH; bóng gây hit khi chạm capsule và thỏa điều kiện damage.
- Khoảng lệch hình ảnh từ điểm cầm sang điểm phóng của ThrowFlow đang được tạm chấp nhận.
- Chưa xác minh bản hiện hành online trên hai máy. Scripted input và NGO/UTP loopback không thay thế bước đó.
- Run/idle v003 đã qua kiểm tra scripted Play Mode và geometry, nhưng cảm giác chuyển động vẫn cần người dùng duyệt bằng gameplay thực.
- Từ nay mặc định chỉ quay camera gameplay ở tốc độ thật. Góc chẩn đoán, slow motion và ảnh kiểm tra phải được xóa sau khi lỗi được xử lý.
- Chỉ tạo build khi người dùng yêu cầu hoặc nhiệm vụ bắt buộc cần build. Cập nhật file này thay vì tạo thêm báo cáo bàn giao theo từng prompt.
