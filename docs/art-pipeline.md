# Art pipeline: Blender → Unity

**[code]** = đã đối chiếu file 2026-11-14 · **[docs]** = theo ghi chép cũ.
Thư mục art **nằm ngoài repo**: `F:/Dodge&Dislodge/DodgeDislodge_Art/`. Chỉ đọc khi cần; xin phép trước khi ghi. Đường dẫn có `&`, nên luôn đặt trong ngoặc kép.

## Công cụ

- **Blender 5.2.2 LTS**, từng chạy qua Blender MCP. [docs: `DodgeDislodge_Art/docs/DD_RoundAthlete_v003_notes.md`, `Female_v001_notes.md`]
- Blender và ffmpeg không có trên PATH của máy này; hỏi đường dẫn khi cần. [kiểm tra 2026-11-14]

## Cấu trúc `DodgeDislodge_Art/` [code: thư mục tồn tại]

| Thư mục | Nội dung |
|---|---|
| `Blender/` | File `.blend` chỉnh sửa được; `Items/`, `Tools/` |
| `Exports/` | FBX bàn giao theo lượt (vd. `Outfit_Collection_v003/`, `Accessory_Collection_v002/`, `Shared_Glue_v001/`, `ThrowFlow_v013/`) |
| `Previews/Current/` | Một thư mục cho mỗi lần sửa hình ảnh (`<NNN>_<YYYY-MM-DD>_<mô tả>`: ảnh trước/sau, `SO-SANH_*`, `GHI-CHU.txt`), `F12/` cho ảnh phím F12, `_cu/` cho clip và ảnh cũ theo mốc; quy ước ở [build-and-test.md](build-and-test.md). `Previews/Archive/` giữ bản cũ hơn |
| `docs/` | `APPROVED_ASSETS.md`, ghi chú/metrics model, bàn giao 2026-10-15 |

File nguồn chính trong `Blender/` [code]:
- Nhân vật: `DD_RoundAthlete_Male_Rig_v019_Glue.blend` (**nguồn animation mới nhất**; v016–v018 giữ đối chiếu), `DD_RoundAthlete_Female_Rig_v002.blend` (chỉ geometry/weight nữ).
- Tóc: `DD_Hair_Collection_v002.blend` (v001, `DD_Hair_IvyLeague_v001.blend` giữ nguyên).
- Outfit: `DD_Outfit_Collection_v003.blend` (10 mesh + 2 body tham chiếu), `DD_NavyTracksuit_Male_v003.blend`, `DD_VarsityBlue_v001.blend`.
- Phụ kiện: `DD_Accessory_Collection_v002.blend` (v001 giữ nguyên).
- Đạo cụ: `DD_Dodgeball_Cherry_v001.blend`, `Items/`.

## Quy tắc export và import

- **Không bao giờ sửa** mesh thân, rig 20 bone, rest pose, weight thân hoặc clip đã duyệt để làm vừa cosmetic. [docs]
- **Giữ GUID:** cập nhật FBX/mesh bằng cách ghi đè đúng đường dẫn Unity cũ cùng `.meta`. Tên thư mục `_v001` trong Unity có thể chứa nội dung v002/v003; phiên bản thật ghi trong doc chủ đề. [docs]
- Nguồn cũ giữ nguyên; mỗi lần sửa lớn tạo `.blend` phiên bản mới. Không xóa Action trong `.blend` chỉ vì chưa export. [docs]
- FBX bàn giao trong `Exports/` phải là đúng bản Unity đang dùng; ghi SHA256 khi bàn giao. [docs]
- Import qua công cụ Editor (`Character*Tools.Prepare`): chuyển mesh sang BodyLocal và bind theo skeleton instance thật của từng model. Chạy trong **bản sao project** nếu công cụ có thể tái tạo scene/prefab. [docs]

## Thư viện animation dùng chung

`Dodge&Dislodge/Assets/Art/Characters/Shared/Animations/` — nam và nữ tham chiếu **cùng** AnimationClip qua `M1Player`; nữ không có clip riêng. [code: file; docs: cách dùng]

| Thư mục | Clip hiện hành |
|---|---|
| `Idle/` | `DD_FreeIdle_v016.fbx` |
| `Locomotion/` | Walk v012 (4 hướng + InPlace); Run v016 ActiveArms (tay không), Run v015 CompactArms (cầm bóng) |
| `Crouch/` | PoseSpace v011, 4 hướng v012 |
| `Throw/` | `NeutralToThrowReady`, ThrowLow/High v013 |
| `Jump_Dash/` | Jump v012, Dash 4 hướng v012 |
| `Heal/` | `Heal_Enter/Loop/Exit.anim` v002 (bake từ v018_HealWrap) |
| `Glue/` | `Glue_Aim.anim`, `Glue_Throw.anim` v001 (từ v019_Glue) |

Sửa locomotion/throw: export lại **đúng Action cần sửa** từ rig nam mới nhất vào **đúng FBX tương ứng** trong thư mục trên, giữ `.meta`, Generic, avatar và cài đặt root hiện có. Root scale 1, không root motion. [docs]

## Script trong `tools/art/` [code: file; docs: cách dùng]

| Script | Chạy trong | Việc |
|---|---|---|
| `character_hair_v001.py`, `character_hair_v002.py` | Blender (`bpy`) | Dựng/tinh chỉnh bộ tóc; v002 là hiện hành |
| `varsity_outfit_v001.py`, `outfit_collection_v002.py`, `outfit_collection_v003.py`, `outfit_v003_parts.py` | Blender, mở file có body tham chiếu trước | Dựng/fit outfit; v003 hiện hành |
| `tracksuit_male_waist_v002.py`, `tracksuit_male_waist_v003.py` | Blender | Sửa hở eo Tracksuit nam; v003 hiện hành |
| `accessory_collection_v001.py`, `accessory_collection_v002.py` | Blender, mở `DD_NavyTracksuit_Male_v002.blend` hoặc collection v003 | Dựng/fit 6 phụ kiện; v002 sửa Gold Chain, Champion Belt, Short Cape |
| `compose_hair_comparison.py` | Python | Ghép ảnh so sánh concept/Unity |
| `encode_*_evidence.py`, `encode_accessory_refinement.py`, `encode_tracksuit_waist.py` | Python + ffmpeg (`python <script> <ffmpeg.exe> <out.mp4>` với một số script) | Ghép capture Unity thật thành clip bằng chứng, không chỉnh hình |

## Tạo outfit mới

1. Trong `DD_Outfit_Collection_v003.blend` (hoặc bản sao phiên bản mới), dựng mesh nam và nữ trên hai body tham chiếu; viết/mở rộng generator trong `tools/art/`.
2. Weight theo bone gần nhất của rig 20 bone, cho chồng lớp ở eo/ống chân để không hở khi gập/ragdoll. Không sửa body.
3. Export FBX nam/nữ vào `Exports/Outfit_Collection_v<NNN>/`.
4. Unity: đặt vào `Assets/Art/Characters/Outfits/<Tên>_v001/`, chạy `CharacterOutfitTools.Prepare` **trong bản sao project**, thêm hai mục vào `Resources/OutfitCatalog.asset` với ID dạng `outfit.<tên>.male.v1` / `.female.v1`, render thumbnail từ Unity.
5. Kiểm tra: `CharacterOutfitChecks`, phần outfit của `CharacterGameplayChecks`; xem chạy/cúi/ném/ragdoll với vài kiểu tóc.
6. Thêm ID **không** cần nâng protocol (OutfitId là chuỗi), nhưng peer chạy build cũ không có ID đó sẽ thấy Default, nên vẫn phải test hai peer cùng build. Đổi cách đồng bộ thì phải nâng protocol. Cập nhật [characters.md](characters.md). [docs + code catalog]

## Tạo phụ kiện mới

1. Dựng trong `DD_Accessory_Collection_v<NNN>.blend` bằng generator `accessory_collection_v<NNN>.py`, fit trên cả hai body.
2. Mỗi vertex một ảnh hưởng, gắn theo Head hoặc bone thân; không thêm bone, collider, Rigidbody hay cloth.
3. Export vào `Exports/Accessory_Collection_v<NNN>/`; Unity `Assets/Art/Characters/Accessories/Collection_v001/`.
4. `CharacterAccessoryTools.Prepare` (bản sao project) để bind và giữ GUID mesh; thêm mục `accessory.<tên>.v1` cho cả hai giới vào `Resources/AccessoryCatalog.asset`; thumbnail từ Unity.
5. Kiểm tra: `CharacterAccessoryChecks`, `CharacterAccessoryGameplay`; xem cùng Hoodie/Tracksuit và tóc dài.
6. Phụ kiện đồng bộ qua `M0aCapsule.AccessoryId` (protocol 5); mục mới chỉ cần có trong catalog cho cả hai giới, không cần đổi protocol. [code]

## Chân dung HUD

Thêm 2026-11-17 (lần sửa 009). **Đã chốt (2026-11-17, quyết định người dùng): chân dung HUD là 12 ảnh render 3D từ model (`Portraits/base/`), nhập nguyên trạng vào `Assets/Art/UI/Portraits_v001/` (build `HudV004_v001`). Ảnh vẽ đè/AI là tùy chọn, hiện không dùng; thư mục `Portraits/ai/` để trống, hạ tầng nhập vẫn giữ cho sau này.** Mỗi kiểu tóc có một chân dung; catalog hiện có **6 kiểu nam + 6 kiểu nữ = 12** (kể cả tóc mặc định; yêu cầu ban đầu ghi 10). [code: `Resources/HairCosmeticCatalog.asset`]

| Bước | Lệnh / nơi | Ghi chú |
|---|---|---|
| 1. Ảnh base | Editor mở, scene `M6bFrontend` đã lưu: tạo `Dodge&Dislodge/Temp/PortraitBase.request` → `Temp/PortraitBase.result` (`Assets/Editor/PortraitBaseTools.cs`) | Ghi `F:/Dodge&Dislodge/DodgeDislodge_Art/Portraits/base/<hairId>.png`: 1024×1024, nền magenta phẳng `#FF00FF`, outfit mặc định, không phụ kiện, tư thế idle t=0, mắt mở, mặt quay sang **phải** người xem 27°. Model dựng bằng một instance riêng `M6aLobbyPreview` (chế độ Character, class không sửa); camera và đèn riêng của công cụ, đèn chép thông số preview Character (`GraphicsRefinement` Preview*). Render 2048 rồi lọc xuống 1024. **Không ghi đè** ảnh đã có. |
| 2. Vẽ đè (tùy chọn, **chưa dùng**) | đặt ảnh vào `Portraits/ai/<hairId>.png` | Nên giữ nền magenta phẳng, mặt quay phải, bố cục như base. Khác kích thước/tỉ lệ vẫn nhập được. |
| 3. Nhập | `python tools/art/import_portraits.py` (từ thư mục repo), rồi `powershell -File "Dodge&Dislodge/scripts/Editor-Control.ps1" -Action Refresh` | Lấy ảnh `ai/` nếu có, không thì `base/`; tách nền magenta (mép mềm, khử màu nền ở mép, kẹp viền tím trong dải 3px), căn ảnh AI vào bounding box phần không trong suốt của ảnh base (mép trên + tâm ngang; co giãn theo cạnh không chạm mép khung; đáy cắt ở cổ được kéo dài tới mép), xuất PNG 512×512 vào `Assets/Art/UI/Portraits_v001/<hairId>.png` (tạo `.meta` một lần, giữ GUID khi nhập lại), ghi `Assets/Resources/HudPortraits.asset`. In ra ảnh nào là AI, ảnh nào là base. |

- **Khung chung của ảnh base:** "đầu" = vùng skin vào xương Head từ đỉnh xuống cằm (đáy submesh vật liệu Face + 12 % chiều cao mặt). Đầu cùng cỡ, cùng vị trí ở cả 12 ảnh. Kiểu tóc cao nhất (mohawk, nhô 0,46 lần chiều cao đầu) chừa 12 % phía trên, nên đầu chỉ chiếm **56 %** chiều cao ảnh, không đạt 70 % như yêu cầu: không thể vừa 70 % vừa chừa 12 % cho mohawk. Thân hình hạt đậu rộng hơn khung nên đầu chạm mép trái/phải. [đo 2026-11-17, `base/_rendered.txt`]
- Bản render nháp đầu (khung lấy cả thân) nằm ở `Portraits/base/_nhap_1/`.
- Hướng dẫn tiếng Việt cho người vẽ: `Portraits/README.txt`.
