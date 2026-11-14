# Nhân vật: model, tóc, outfit, phụ kiện

Đường dẫn code tính từ `Dodge&Dislodge/Assets/`. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.
Cách tạo asset mới: [art-pipeline.md](art-pipeline.md). Đồng bộ mạng: [networking.md](networking.md).

## Model

| | Nam | Nữ |
|---|---|---|
| Model gameplay | `Art/Characters/RoundAthleteMale/DD_Male_Crouch_Model_v011.fbx` | `Art/Characters/RoundAthleteFemale/DD_Female_Model_v002.fbx` |
| Prefab hiển thị | trong `M1/M1Player.prefab` | `Resources/FemaleCharacterVisual.prefab` |
| Ragdoll visual | `RoundAthleteMale/RagdollVisual_v002/DD_Male_RagdollVisual_v002.prefab` | `RoundAthleteFemale/DD_Female_Ragdoll_v002.prefab` |

Rig chung 20 bone, Generic, root scale 1, không root motion; nữ dùng chung clip của nam. Không sửa rig/rest pose/weight thân để làm vừa trang phục. [docs]
Biểu cảm: chớp mắt bật mặc định; tắt bằng `-dd-expression off`. Ragdoll dùng mắt "@" và halo, không chớp mắt. [docs]

## Lưu appearance

`Scripts/M1/M1AppearanceStore.cs`: PlayerPrefs `dd.appearance.v1`, lưu riêng tóc/outfit/phụ kiện cho từng giới; phụ kiện mặc định `accessory.none` (`:7,13`). ID không hợp lệ → Default đúng giới. Màn CHARACTER: APPLY mới lưu; BACK/Esc hỏi APPLY / DISCARD / STAY khi có thay đổi. [code: store; docs: luồng UI]
`-dd-character male|female` và `Resources/CharacterTestSettings.asset` là override cho test. [code: flag tồn tại]

## Tóc — đồng bộ qua mạng

Catalog `Resources/HairCosmeticCatalog.asset`, 12 mục (6 mỗi giới) [code]:
`hair.default.male` (Classic Tuft), `hair.default.female` (High Ponytail), `hair.mohawk.brown.v1`, `hair.ivy_league.brown.v1` (chỉ nam), `hair.curls.brown.v1`, `hair.modern_bowl.brown.v1`, `hair.soft_mullet.brown.v1`, `hair.twin_buns.brown.v1`, `hair.short_wolf_cut.brown.v1`, `hair.asymmetric_pixie.brown.v1`, `hair.hime_cut.brown.v1`, `hair.double_bubble_braids.brown.v1`.

- Code: `M1HairCatalog`, `M1HairPresentation`, `M1CharacterVisual`; nhánh ragdoll `Scripts/M3/M3ModelVisual.cs`. Một MeshRenderer con gắn Head, đổi `sharedMesh`. [code: file; docs: cách gắn]
- Sửa tóc dùng Hair v002 (`tools/art/character_hair_v002.py`); thư mục Unity có tên v001 nhưng nội dung là v002 (giữ GUID). [docs]
- ⚠ Fallback `"hair.default"` trong `M1CharacterVisual.cs:66` và `M3ModelVisual.cs:59` không phải ID catalog. [code]

## Outfit — đồng bộ qua mạng (Collection v003)

Catalog `Resources/OutfitCatalog.asset`, 12 mục [code]:

| Bộ | Nam | Nữ |
|---|---|---|
| Default | `outfit.default.male` | `outfit.default.female` |
| Varsity Blue | `outfit.varsity_blue.male.v1` | `outfit.varsity_blue.female.v1` |
| Varsity Orange | `outfit.varsity_orange.male.v1` | `outfit.varsity_orange.female.v1` |
| Cream Raglan | `outfit.cream_raglan.male.v1` | `outfit.cream_raglan.female.v1` |
| Navy Tracksuit | `outfit.navy_tracksuit.male.v1` | `outfit.navy_tracksuit.female.v1` |
| Coral Hoodie | `outfit.coral_hoodie.male.v1` | `outfit.coral_hoodie.female.v1` |

- Asset: `Art/Characters/Outfits/{VarsityBlue,VarsityOrange,CreamRaglan,NavyTracksuit,CoralHoodie}_v001/`. Tên `_v001` là đường dẫn giữ GUID, không phải phiên bản fit. Tracksuit nam đã là fit v003 (sửa hở eo). [docs]
- Code: `M1OutfitCatalog`, `M1OutfitPresentation`, `M6aLobbyPreview`, `M3ModelVisual`; công cụ `Editor/CharacterOutfitTools.cs`, `CharacterOutfitChecks.cs`, `TracksuitWaistChecks.cs`. [code]
- Còn mở: chưa bảo đảm không clipping với mọi tổ hợp tóc/động tác; nếp gập nhỏ khi ragdoll cần người dùng duyệt. [docs]

## Phụ kiện — **đồng bộ qua mạng từ protocol 5** (Accessories v002 + sync v001)

Catalog `Resources/AccessoryCatalog.asset`, 14 mục = 7 mỗi giới [code]:
`accessory.none`, `accessory.gold_chain.v1`, `accessory.silver_helix.v1`, `accessory.black_shades.v1`, `accessory.champion_belt.v1`, `accessory.headphones.v1`, `accessory.short_cape.v1`.

- Một món mỗi nhân vật. Gắn theo Head/skeleton thật, mỗi vertex một ảnh hưởng, không thêm bone/collider/cloth. Champion Belt có morph `BeltClothFit` mở theo outfit. Phụ kiện bị loại khỏi tính support/floor của ragdoll. [docs]
- **Đồng bộ (2026-11-15, đã code; chưa test runtime):** `M0aCapsule.AccessoryId` (FixedString64, owner ghi từ `SavedAccessory` đã Apply; `Scripts/M0a/M0aCapsule.cs:35-36,47-49,56`). `M1CharacterVisual.RequestedAccessoryId` dùng ID mạng khi đã spawn (`Scripts/M1/M1CharacterVisual.cs:56`); Room Lobby đọc `Card.Accessory` (`Scripts/M6a/M6aRoomPresenter.cs:38,57`, `Scripts/M6a/M6aFrontend.Lobby.cs:63`). `M1AccessoryPresentation.RequestedFor` (`Scripts/M1/M1AccessoryPresentation.cs:14`) chỉ còn là fallback trước khi spawn. ID thiếu/sai → `accessory.none` (`M1AccessoryCatalog.ValidId`). Chi tiết: [networking.md](networking.md). [code]
- **Belt/Cape trên máy đối phương** không cần dữ liệu mạng riêng: `BeltClothFit` tính từ outfit đang mặc trên cùng model (outfit đã đồng bộ); `CapeHemSway` chạy trong vòng presentation chung từ `PresentedSpeed`/`PresentedReleaseWeight` (`Scripts/M1/M1CharacterVisual.cs:249`, không gắn điều kiện owner). [code; chưa xem runtime]
- **Đã biết: ragdoll có Short Cape thì vạt áo đứng yên** (model ragdoll là instance riêng, không gọi `AnimateCape`). Giống hệt phía owner từ trước; không phải lỗi đồng bộ, chưa có kế hoạch sửa. [code]
- Code/công cụ: `M1AccessoryPresentation`, `M6aLobbyPreview.RegisterAccessory`, `Editor/CharacterAccessoryTools.cs`, `CharacterAccessoryChecks.cs`, `CharacterAccessoryGameplay.cs`. [code]
- Còn lại: test Play Mode `AccessoryGameplay` (check remote đã đổi thành "remote shows owner applied accessory"), build và test Editor + exe (xem [CURRENT.md](CURRENT.md#backlog-theo-thứ-tự)).
