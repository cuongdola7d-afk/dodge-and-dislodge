# Đồ họa: Low/High, ánh sáng, khán giả, sân

Đường dẫn code tính từ `Dodge&Dislodge/Assets/`. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.
**Chỉ sửa khi được yêu cầu:** camera, màu sân, ánh sáng, vật liệu và model nhân vật chỉ được sửa khi người dùng ra lệnh rõ ràng cho đúng việc đó; không tự ý sửa, kể cả khi thấy lỗi (chỉ báo cáo). Xem [CURRENT.md](CURRENT.md#hình-ảnh-chỉ-sửa-khi-được-yêu-cầu).

## Chất lượng Low / High

- Bộ điều khiển: `Scripts/M6b/M6bGraphics.cs`. Lựa chọn lưu trong setting `dd.m6b.graphics`, đổi trong Settings (menu chính hoặc Esc trong trận). [code]
- Cờ dòng lệnh: `-dd-quality low|high`; `-dd-graphics-look refined|previous` (`M6bGraphics.cs:53-54`, `:86`). [code]
- High pipeline: MSAA 4×, shadow atlas 4096, khoảng cách 110 m, 4 cascade (0,5 / 0,7 / 0,86). Low dùng `Gym_PC_RPAsset`. [code: High; docs: tên Low]

## Hai lớp profile — dễ nhầm

| Profile | Nạp từ | Khi nào dùng | Ánh sáng (key / shadow) |
|---|---|---|---|
| **Refinement (Look v003)** — mặc định từ 2026-11-15 | `Resources/GraphicsRefinement.asset` (`Enabled: 1`) → lighting và grading ở `Art/Graphics/Lookdev_v003/`; vật liệu (Surfaces) và reflection vẫn ở `Lookdev_v002/` | luôn, trừ khi `-dd-graphics-look previous` | Low 1,5 / 0,42 · High 1,5 / 0,5, màu key (1; 0,95; 0,87), cookie mềm nền 0,80 |
| Profile Low/High v001 | `Resources/M6bGraphicsProfile.asset` → `Art/Graphics/LowHigh_v001/High_Daylight.asset` | chỉ với `-dd-graphics-look previous` | High 1,9 / 0,5 |

Nguồn: `M6bGraphics.cs:47-54,103-111` [code]. Refinement còn thay material, grading Volume (`HighGrading/LowGrading`), đèn "sky fill" và reflection phòng.
**Lỗi thời trong archive:** dòng 594 (1,4 / 0,32) và 781-787 (High 1,50 / 0,48, "không có Volume") không còn đúng.

## Sân — SchoolGym v003, kích thước v002

- Phòng `RoomWalls_v002.asset`: 34,28 × 29,1 m; vị trí spawn theo tỉ lệ 0,4167 / 0,5. `M1ArenaLayout.cs:29` chỉ ghi đè rộng/sâu sân, không đổi mốc co sân. [code]
- Asset sân: `Art/Arena/SchoolGym/Revision_v003/`. Scene rollback `M6bFrontend_v002_Rollback.unity` trong đó là bản cũ (protocol 2), không build. [code]

## Khán giả — Crowd v001

- `Scripts/M1/M1Crowd.cs`, cài từ `M1ArenaLayout.cs:41`; object "Seated crowd - shared local animation". 96 ghế, mesh `SeatedCrowd.asset`, animation local (không qua mạng), 30 Hz. [code]
- Tham số: `Resources/GymCrowdProfile.asset`. [code]

## Ánh sáng nhân vật

`M1ToyLook.SetPresentationLighting` nhận lighting từ profile đang bật. Menu Editor `Dodge & Dislodge/Art Trial/Toy materials and lighting` hoặc `-dd-male-look toy` cho chế độ thử. [code: hàm; docs: menu]

## Preview nhân vật (menu chính, màn Character, Room Lobby) — Preview light v002 (2026-11-15)

`Scripts/M6a/M6aLobbyPreview.cs` dựng một sân khấu riêng cho preview: camera trực giao, nền trong suốt, không post-processing, không bóng đổ, đèn Directional riêng, ambient Trilight riêng. Look v003 và Arena colour không ảnh hưởng preview. Thông số nằm trong `Resources/GraphicsRefinement.asset` (các trường `Preview*`). [code]

- **Chuỗi vật liệu của preview trùng với trong trận** (đã kiểm 2026-11-15, không phải sửa): thân và tóc đi gốc → ToyLook (`M6aLobbyPreview.cs:150,156`) → `M6bGraphics.Resolve` mỗi khi mức Low/High đổi (`Tick`, cùng file); outfit và phụ kiện dùng vật liệu catalog rồi cũng qua `Resolve` (`RegisterCosmetic`). Trong trận: `M1ToyLookBinding` + `Resolve` (`Scripts/M1/M1ToyLook.cs:62-66`), tóc ở `Scripts/M1/M1HairPresentation.cs:67-69`. Ghi chú cũ "preview không qua Resolve" là sai.
- Màn Character chiếu key (và rim, bounce) từ phía đối xứng (đổi dấu góc yaw), fill cố định 0,55 ở góc (10°, 45°) (`M6aLobbyPreview.cs`, khối render).

| Thông số | Trước | Sau | Ghi chú |
|---|---|---|---|
| Key: màu / cường độ / góc | (1; 0,94; 0,84) / 1,8 / (35°, 125°) | (1; 0,91; 0,78) / 1,7 / (42°, 112°) | Ấm hơn, chiếu nghiêng hơn |
| Fill: màu / cường độ | (0,83; 0,91; 1) / 0,3 | (0,72; 0,8; 1) / 0,32 | Góc không đổi |
| Rim (mới) | không có | (1; 0,97; 0,9) / 1,8 / (18°, −75°) | Directional từ phía sau-bên, không bóng |
| Bounce (mới) | không có | (1; 0,82; 0,6) / 0,5 / (−55°, 180°) | Directional hắt từ dưới lên; chiếu các mặt úp xuống |
| Ambient ground | (0,32; 0,29; 0,25) | (0,42; 0,36; 0,29) | Sky, equator không đổi |
| Khử răng cưa | không (MSAA tắt, 768×960) | Ở High: render 2× (1536×1920) có mip, UI thu nhỏ; Low giữ nguyên | `M6aLobbyPreview.Supersample`, `EnsureTarget` |

- **Vì sao không dùng MSAA:** thử target 4× MSAA cho camera preview này cho ra ảnh rỗng hoàn toàn (alpha và màu đều 0; ảnh `20261115_band-msaa_before_character-band-*_v001/v002.png`). Chưa tìm nguyên nhân; dùng supersampling 2× thay thế.
- **Hai đường đen ở mép băng đô** (người dùng báo, thấy ở màn Character): băng đô là một ống mỏng khép kín quanh đầu (submesh 8 của `MaleBodyExpressions.asset`, submesh 6 của `FemaleBodyExpressions.asset`), pháp tuyến làm mượt liên tục; ở mép dưới pháp tuyến chĩa xuống (−0,97), ở mép trên chĩa lên (0,94), mỗi mép rộng khoảng 1 cm. Mép dưới không nhận key hay fill, chỉ còn ambient ground; đo trên ảnh cận: dải tối có màu (62; 26; 17), tức màu băng đô ở khoảng 5% độ sáng. Nâng ambient ground lên (0,75; 0,62; 0,5) chỉ đưa dải này lên (106; 40; 23), nên ambient không phải toàn bộ nguyên nhân: renderer Low và High đều bật SSAO và khe băng đô–đầu là chỗ SSAO tô tối (suy luận, chưa tắt SSAO để đối chứng). Đèn bounce chiếu thẳng vào mặt úp nên dải tối lên (182; 69; 35) và không còn đọc thành đường đen; supersampling làm hết răng cưa. Mép trên (giáp tóc) vẫn hơi tối vì nằm dưới khối tóc. Sửa triệt để là việc mesh (bo mép, xem đề xuất trong báo cáo ngày 2026-11-15), chưa làm.
- **Quay về:** `git revert` commit "look: preview lighting with rim and bounce, 2x supersampling at High"; hoặc đặt `PreviewRimIntensity` và `PreviewBounceIntensity` về 0 và trả các giá trị cột Trước.
- **Ảnh** (Editor Play Mode, màn Character, camera trực giao của preview render ngoài màn hình 1920×1080 trên nền phẳng; không phải exe): thư mục `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/005_2026-11-15_anh-sang-preview-rim-bounce` (`SO-SANH_nam-*`, `SO-SANH_nu-*`, `SO-SANH_bangdo-*`; các ảnh thử viền đen là `nhap_thu-*`).
- Chưa xem: preview ở menu chính và Room Lobby với đèn mới (công cụ chụp chỉ chụp màn Character); exe.

## Shader nhân vật stylized v001 — thân, mặt, mũi/tai (2026-11-15; **đang dùng bản mờ B**)

**Trạng thái (2026-11-16, lần sửa 007):** người dùng không chọn bản bóng (quá bóng loáng) và **chọn B (`_Matte`)** trong ba phương án dưới. Ba dòng Surfaces trong `Resources/GraphicsRefinement.asset` trỏ sang vật liệu `_Matte` (Low và High), nên thân, mặt, mũi/tai của cả nam và nữ dùng B trong trận, ragdoll và preview. Tóc, băng đô, mắt, quần, outfit, phụ kiện vẫn là URP Lit.

| Phương án | Vật liệu | Khác bản bóng ở đâu |
|---|---|---|
| A | `Lookdev_v002/{Low,High}_DD_MAT_*_Toy.mat` (URP Lit) | — |
| **B (đang dùng)** | `CharacterStylized_v001/{Low,High}_DD_MAT_*_Matte.mat` | Điểm bóng 0, rim 0; tint vùng tối gần trung tính: thân (0,11; 0,12; 0,16), da (0,16; 0,12; 0,11); ngưỡng 0,45, độ mềm 0,55; direct 1,0; ambient 1,0 |
| C | `…_MatteRim.mat` | Như B, rim 0,12 (màu thân (0,8; 1; 1), da (1; 0,92; 0,8); độ rộng 3) |

Đo trên ảnh `nam-34` (màu trung bình vùng thân): A (58; 193; 186), B và C (61; 203; 194). **Quay về A** = trỏ ba dòng Surfaces lại `Lookdev_v002` (GUID ở mục "Gắn và quay về" bên dưới) hoặc `git revert` commit "look: matte stylized variants; body/face/ears use B (matte)"; đổi sang C = trỏ sang `_MatteRim`. Chưa có trong build nào. Phần dưới đây mô tả shader và bản bóng (commit `81d329fd`).

`Art/Graphics/CharacterStylized_v001/CharacterStylized.shader` (`DodgeDislodge/CharacterStylized`), viết tay bằng HLSL cho URP 17.6. Chỉ màu trơn, opaque. Áp cho ba vật liệu: thân/tay chân (Turquoise), mặt (FacePeach), mũi/tai (NoseWarmPeach), cả nam và nữ (nữ dùng chung ba vật liệu ToyLook của nam theo `Resources/MaleToyLookSettings.asset`). Tóc, băng đô, mắt, quần, outfit, phụ kiện vẫn là URP Lit. [code + ảnh]

- **Cách tính:** chuyển sáng tối bằng `smoothstep` quanh ngưỡng N·L; phía tối giữ một phần ánh sáng nhân với màu tint (không rơi về xám/đen); điểm bóng Blinn-Phong rộng; rim fresnel theo góc nhìn, yếu hơn ở phía khuất đèn chính; ambient từ SH. Đèn phụ cộng thêm theo cùng ramp, không có phần tint.
- **Hỗ trợ:** main light và additional lights (Forward và Forward+ / `_CLUSTER_LIGHT_LOOP`), light layers (preview dựa vào đây để không ăn đèn sân), light cookie, nhận bóng (cascade, soft), SSAO, fog; pass `ShadowCaster`, `DepthOnly`, `DepthNormals`; một khối `UnityPerMaterial` duy nhất cho mọi pass (điều kiện của SRP Batcher). Skinning và blend shape do Unity xử lý trước shader.
- **Chưa hỗ trợ:** texture, normal map, alpha test, trong suốt, emission, lightmap, shadowmask, probe volume, reflection probe (không có phản chiếu môi trường), điểm bóng và rim từ đèn phụ, bóng đổ cho đèn phụ chưa được thử, deferred, motion vector riêng, chế độ debug của URP.

| Tham số | Thân | Mặt | Mũi/tai |
|---|---|---|---|
| `_BaseColor` | (0,2; 0,75; 0,81) | (1; 0,69; 0,47) | (0,94; 0,53; 0,34) |
| `_ShadeColor` (tint phía tối) | (0,5; 0,62; 0,95) | (0,95; 0,62; 0,62) | (0,92; 0,6; 0,6) |
| `_RampThreshold` / `_RampSoftness` | 0,3 / 0,6 | 0,3 / 0,6 | 0,3 / 0,6 |
| `_DirectStrength` / `_AmbientStrength` | 0,55 / 0,75 | 0,5 / 0,7 | 0,5 / 0,7 |
| `_RimColor` / `_RimStrength` / `_RimPower` | (0,75; 1; 1) / 0,3 / 3 | (1; 0,9; 0,75) / 0,2 / 3 | (1; 0,9; 0,75) / 0,2 / 3 |
| `_SpecColor` / `_SpecStrength` / `_SpecPower` | trắng / 0,3 / 14 | trắng / 0,18 / 18 | trắng / 0,2 / 18 |

- Vật liệu: `CharacterStylized_v001/{Low,High}_DD_MAT_{Turquoise,FacePeach,NoseWarmPeach}_Stylized.mat`. Low và High hiện cùng giá trị.
- **Gắn và quay về:** ở commit `81d329fd` ba dòng Surfaces trong `Resources/GraphicsRefinement.asset` trỏ sang vật liệu bản bóng; từ lần sửa 007 chúng trỏ sang bản mờ B (`_Matte`). Vật liệu cũ không sửa. Quay về = `git revert` commit "look: stylized character shader trial on body/face/ears", hoặc trỏ lại Low/High: Turquoise → `3ef334c1b2aba8549ab11bfacd9cc2c7` / `8537e36203950d945922256de761f2ab`; FacePeach → `8d0c2010136ce0241b3d9280015bcfe9` / `75ec039f375c9b142bb429266b6ed495`; NoseWarmPeach → `334c768222f0c7744bdd534f130cd550` / `9090f73668fc1464a8ea3f75982e4c1f` (các file trong `Lookdev_v002/`).
- **Ảnh** (Editor Play Mode; không phải exe): bản bóng ở `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/006_2026-11-15_shader-stylized-ban-bong` (8 `SO-SANH` preview, 3 `SO-SANH_tran-*`); so sánh A/B/C ở `…/007_2026-11-15_so-sanh-3-chat-lieu` (`SO-SANH_nam-34`, `SO-SANH_nam-dau`, `SO-SANH_nu-truoc`, `SO-SANH_bangdo-sau`). Trong ảnh trận của 006: nhân vật vẫn đổ bóng xuống sàn; ragdoll dùng đúng vật liệu mới; nhân vật của fixture mặc tracksuit/hoodie nên phần thân lộ ra ít.
- **Chi phí (ước tính, chưa đo):** fragment shader ngắn hơn URP Lit (không lấy mẫu texture, không reflection probe, không BRDF vật lý); thêm một `pow` cho điểm bóng và một cho rim. Chỉ áp cho hai nhân vật, nên chi phí không đáng kể so với sân và khán giả. Số biến thể shader: vài chục từ các `multi_compile` chuẩn của URP.
- **Tai nghe đổi màu trong ảnh trận** (lần sửa 006) là lỗi `M1ToyLookBinding`, đã sửa ở lần 008 (xem mục dưới).

## Chất liệu B (mờ) cho toàn nhân vật — lần sửa 008 (2026-11-16)

Cùng shader và cùng thông số với B của lần 007 (điểm bóng 0, rim 0, ngưỡng 0,45, độ mềm 0,55, direct 1,0, ambient 1,0), màu nền giữ như vật liệu cũ; tint vùng tối (0,11; 0,12; 0,16) cho màu lạnh, (0,16; 0,12; 0,11) cho màu ấm. Vật liệu `CharacterStylized_v001/{Low,High}_<tên>_Matte.mat`; Low và High cùng giá trị. [code + ảnh]

| Nhóm | Sang B | Giữ URP Lit |
|---|---|---|
| Thân (lần 007) | `DD_MAT_Turquoise`, `DD_MAT_FacePeach`, `DD_MAT_NoseWarmPeach` | — |
| Thân (lần 008) | `DD_MAT_HairBrown` (mọi kiểu tóc), `DD_MAT_HeadbandCoral`, `DD_MAT_HemCream`, `DD_MAT_ShortsNavy`, `DD_MAT_WaistbandNavy` | `DD_MAT_EyeInk` (giữ điểm sáng ở mắt) |
| Outfit | `Varsity_Blue`, `Varsity_Cream`, `Varsity_Orange`, `Varsity_OrangeBody`, `Hoodie_Coral`, `Hoodie_DarkCoral`, `Raglan_Navy` (toàn bộ vật liệu trong `OutfitCatalog`) | — |
| Phụ kiện | `ACC_Ink`, `ACC_Navy`, `ACC_Cream`, `ACC_Red` | `ACC_Gold`, `ACC_LightGold`, `ACC_Silver`, `ACC_Lens` |

- **Cách gắn:** năm vật liệu thân đã có dòng Surfaces (Original = bản ToyLook) nên chỉ trỏ lại Low/High. Outfit và phụ kiện không qua ToyLook: thêm 11 dòng Surfaces mới với Original = chính vật liệu trong catalog. Không sửa catalog hay vật liệu cũ.
- **Sửa kèm (lỗi `M1ToyLookBinding`):** binding trước đây chụp danh sách renderer và vật liệu lúc tạo, rồi gán lại bản chụp mỗi khi đổi Low/High, nên tóc/outfit/phụ kiện đổi sau đó bị trả về vật liệu cũ (tai nghe thành bạc, Navy Tracksuit thành Hoodie). Nay mỗi lần đổi mức, binding lấy vật liệu đang hiển thị, tra ngược về vật liệu gốc (`M6bGraphics.Unresolve`, `M1ToyLook.Source`) rồi áp lại (`M1ToyLook.Present`: ToyLook rồi Low/High). Outfit, phụ kiện và tóc gọi `Present` ngay khi gán vật liệu, nên món mới đeo cũng mờ ngay. Preview dùng `Resolve(Unresolve(m))` để đổi Low/High đúng. Kiểm tra: `Temp/CosmeticQualityCheck.request` (xem [build-and-test.md](build-and-test.md)).
- **Quay về:** `git revert` commit "look: matte stylized material for hair, trims, outfits, cloth accessories" (chất liệu) và/hoặc "fix: re-resolve cosmetic materials on quality change" (lỗi). Hoặc sửa tay `Resources/GraphicsRefinement.asset`: xóa 11 dòng Surfaces của outfit/phụ kiện; trỏ Low/High của HairBrown → `d66c0e91df146084692b9d28e714d645` / `f52f430ddd45a98448f0144e6f2184eb`, HeadbandCoral → `1eefaf740928bf64985e77fc661fc1aa` / `e29cd31a6ef9ae94a831c5bfbde2446a`, HemCream → `2f1bd900862f31444b4f91b90ede49e0` / `12495c243e8b1544ab9269d994701083`, ShortsNavy → `ff4e9c63d115df44ba3a7f51e6e62605` / `6c2d127ee669b1d41adc22c0ef8db9f2`, WaistbandNavy → `da11ca52117f15b4abd721764b57ec3c` / `b1a385c0adb3ef0439618646524452dc` (các file trong `Lookdev_v002/`).
- **Ảnh** (Editor Play Mode; không phải exe): `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/008_2026-11-16_chat-lieu-B-toan-nhan-vat` — preview `SO-SANH_nam-34`, `SO-SANH_nam-dau`, `SO-SANH_nu-truoc`, `SO-SANH_bangdo-sau`, `SO-SANH_phukien-tainghe`, `SO-SANH_outfit-hoodie`; trong trận `SO-SANH_tran-1start`, `SO-SANH_tran-3highflight`, `SO-SANH_tran-5items`. Khác biệt nhỏ: bớt bóng trên tóc, tai nghe, hoodie; màu gần như cũ.

## Hiện trạng màu sắc và ánh sáng TRƯỚC Look v003 (khảo sát 2026-11-15, chỉ đọc code/asset)

Bảng dưới mô tả look v002 (trước 2026-11-15). Phần đèn, cookie và Volume đã được thay bởi Look v003 (mục kế tiếp); phần pipeline, vật liệu sân, bóng và vật phẩm vẫn đúng.

Ảnh tham chiếu: `F:/Dodge&Dislodge/DodgeDislodge_Art/Preferences/Style Concept 02_ High school gym showdown.png` (chỉ lấy màu, ánh sáng, bối cảnh; nhân vật theo model hiện tại) và `Dodge&Dislodge/docs/art-reference/m6b/gameplay-hud.png` (cùng phòng gym, nhân vật tròn). Giá trị dưới đây là của profile mặc định (Refinement / Lookdev v002). [code]

| Phần | Hiện trạng | Nguồn |
|---|---|---|
| Đèn key | Một Directional realtime, bóng mềm. Lúc chạy: 2,3; màu (1; 0,94; 0,85); góc (43°, 170°); shadow 0,42 Low / 0,5 High. Giá trị lưu trong scene (1,4; shadow 0,32) bị ghi đè lúc chạy | `Scenes/M6bFrontend.unity:1003-1040`; `Art/Graphics/Lookdev_v002/{Low,High}_Daylight.asset`; `Scripts/M1/M1ToyLook.cs:52-56` |
| Đèn fill | "Gym soft sky fill": Directional không bóng tạo bằng code; (1; 0,93; 0,83), 0,55 | `Scripts/M6b/M6bGraphics.cs:80-85,108`; `Resources/GraphicsRefinement.asset` |
| Sọc nắng | Cookie trên đèn key: `Art/Arena/SchoolGym/Revision_v003/Daylight_WindowCookie_512.png`, chiếu 44×42 m từ (0, 12, 0). **Nền 0,42, trong 9 ô cửa 0,98, thanh song 0,80** (file hiện có do `Editor/HudSceneLookTools.cs:39-47` sinh lại; đã dựng lại công thức và so trùng từng pixel). Hằng số 0,60 trong `GymArenaPolishTools` là bản cũ hơn, không phải file đang dùng. Không phải bóng đổ của cửa sổ | `M1ToyLook.cs:53-54`; `HudSceneLookTools.cs:39-47` |
| Ambient / phản chiếu | Trilight ghi đè lúc chạy (sky 0,7; 0,78; 0,89). Một reflection probe trong prefab sân, box 42×20×48, cường độ 0,6, 128 px, cubemap `Lookdev_v002/Gym_Reflection.exr`. Không lightmap bake, không point/spot | `High_Daylight.asset`; `SchoolGym_v003.prefab`; `M6bGraphics.cs:109` |
| Volume | Một Volume global tạo bằng code (priority 30), profile `Art/Graphics/Refinement_v001/{Low,High}_Colour.asset`: postExposure 0,1; contrast 10; saturation 6; White Balance 0/0; Tonemapping Neutral. **Không có Bloom, Vignette, DoF** | `M6bGraphics.cs:75-79,103` |
| Pipeline | Low: `Revision_v003/Gym_PC_RPAsset.asset` + `Settings/PC_Renderer.asset`, MSAA 1×. High: `LowHigh_v001/High_Pipeline.asset` + `High_Renderer.asset` (SSAO), MSAA 4×. Cả hai: HDR bật, shadow 4096 / 110 m / 4 cascade, grading LDR LUT 32. Màu Linear | asset pipeline; `ProjectSettings/ProjectSettings.asset` |
| Sàn | `Lookdev_v002/{Low,High}_Maple.mat` thay cho `Maple_Satin_Clearcoat.mat`: `Refinement_v001/Honey_Maple_1024.png`, smoothness 0,66, spec 0,1; mesh một tấm `ContinuousFloor.asset` | `Resources/GraphicsRefinement.asset` (Surfaces) |
| Viền sân | `Flat_Coral_Border.mat` (0,91; 0,25; 0,19); dải phẳng rộng 0,4 m, không vạch sọc; mesh `GymBatch_0` | prefab sân |
| Vạch kẻ | Trang trí: mesh `GymBatch_1/2/3`, rộng 0,13–0,15 m, `Court_Blue/Orange/White.mat`. Vạch biên và vạch giữa: hình hộp trong scene rộng 0,07 m | prefab sân; `Scripts/M1/M1ArenaLayout.cs:45,47` |
| Tường, cửa sổ | `Warm_Ivory_Plaster.mat` (0,93; 0,88; 0,76; **đã đổi 2026-11-15, xem mục Arena colour**); đệm navy cao 2 m `School_Navy_Padding.mat`; 9 ô cửa tường sau + 7 ô mỗi tường bên, mỗi ô khoảng 3,65×4,8 m; cảnh ngoài `Outdoor_Daylight.mat` (Unlit) | prefab sân |
| Khán đài, khán giả, băng rôn | Chỉ phía sau: 5 bậc gỗ, ghế xanh, khán giả hình cầu/hộp + `M1Crowd` 96 ghế. Băng rôn là hình hộp màu trơn. **Không có rổ bóng** (chỉ tấm bảng hình hộp), không khán đài bên, không khán giả tiền cảnh | prefab sân |
| Bóng | `Art/Props/DodgeballCherry_v001/DD_Dodgeball_Cherry_v001.prefab`, đường kính 0,42 m; vệt là `LineRenderer` 0,07 → 0,015 m, dài 0,25 m (LOW) / 0,6 m (HIGH) | `M4c/BallSettings.asset`; `Scripts/M0d/M0dArena.cs:132-135,201-204` |
| Vật phẩm | `Resources/SupportItems/DD_Healpack`, `DD_PowerGlove`, `DD_GlueGrenade`; bán kính 0,25 m; vòng dưới chân, tia lóe, nhấp nhô 0,03 m | `M4b/UtilitySettings.asset:19`; `Scripts/M4b/M4bGroundItemEffect.cs` |

**Sinh bằng code:** toàn bộ sân (`SchoolGym_v003.prefab`, các `GymBatch_N.asset`, tường, texture sàn, cookie, cảnh ngoài cửa sổ) do `Editor/GymArenaPolishTools.cs` `Prepare()` dựng từ hình hộp và dải mesh; không có nguồn Blender cho sân. Màu `.mat` hiện hành khớp `Editor/HudSceneLookTools.cs`, khác hằng số trong `GymArenaPolishTools`. Đổi màu chỉ cần sửa `.mat`; đổi bề rộng viền, vạch sọc, độ dày vạch trang trí hay hình tường phải sinh lại mesh. Các tool này ghi đè hình ảnh/scene nếu bị gọi: xem bảng cảnh báo trong [../CLAUDE.md](../CLAUDE.md).

Chưa đọc: giá trị `Low_Colour.asset` so với High; vật liệu bên trong prefab bóng và vật phẩm; `CrowdTools`, `GymArenaTools`, `GymArenaRevisionTools`, `CherryBallTools`, `SupportItemsTools`.

## Look v003 — Mức 1 đã làm (2026-11-15)

Chỉ post-processing, đèn và cookie; không đổi mesh, vật liệu sân, camera, HUD hay gameplay. Bản v002 và cookie cũ giữ nguyên. Low và High dùng cùng giá trị, trừ shadow. [code + ảnh]

| Thông số | v002 | v003 | File v003 (`Art/Graphics/Lookdev_v003/`) |
|---|---|---|---|
| Key: cường độ | 2,3 | 1,5 | `{Low,High}_Daylight.asset` |
| Key: màu | (1; 0,94; 0,85) | (1; 0,95; 0,87) | như trên |
| Ambient sky | (0,7; 0,78; 0,89) | (0,76; 0,77; 0,76) | như trên |
| Ambient equator | (0,6; 0,58; 0,53) | (0,63; 0,59; 0,52) | như trên |
| Ambient ground | (0,48; 0,43; 0,36) | (0,5; 0,44; 0,35) | như trên |
| Cookie | nền 0,42 / ô 0,98 / song 0,80; mép 1,40–1,85 và 1,55–2,15 | nền 0,80 / ô 1,00 / song 0,94; mép 0,9–2,3 và 1,0–2,7 | `Daylight_WindowCookie_Soft_512.png` |
| Sáng trực tiếp ngoài / trong ô nắng | 0,97 / 2,25 (2,3 : 1) | 1,20 / 1,50 (1,25 : 1) | (tính từ hai dòng trên) |
| Fill: màu | (1; 0,93; 0,83) | (1; 0,92; 0,79) | `Resources/GraphicsRefinement.asset` |
| postExposure | 0,1 | 0,05 | `{Low,High}_Colour.asset` |
| Contrast | 10 | 14 | như trên |
| Saturation | 6 | 10,5 | như trên |
| White Balance temperature | 0 | 4 | như trên |
| Bloom | không có | threshold 1,25; intensity 0,3; scatter 0,65; tint (1; 0,95; 0,85) | như trên |
| Vignette | không có | intensity 0,2; smoothness 0,45; màu (0,1; 0,05; 0,02) | như trên |
| Tonemapping, DoF | Neutral, không DoF | không đổi | — |

- Không đổi: góc key (43°, 170°), shadow 0,42 / 0,5, cường độ fill 0,55, kích thước và gốc cookie, reflection, vật liệu.
- **Quay về v002:** trong `Resources/GraphicsRefinement.asset` trỏ lại `LowLighting` → `eecc69ea5f3dd4743a239550b389db20`, `HighLighting` → `281b954fb3b439841a59208cbc9185fd` (`Lookdev_v002/{Low,High}_Daylight.asset`), `LowGrading` → `4501ad5a3644cb14d98fba1497d0f4cf`, `HighGrading` → `732cea0dac465234cbf832642d4d9430` (`Refinement_v001/{Low,High}_Colour.asset`), `FillColor` → (1; 0,93; 0,83); hoặc `git revert` commit look. Thư mục `Lookdev_v003/` có thể để nguyên.
- **Ảnh** (Editor Play Mode, render ngoài màn hình 1920×1080, có post-processing, không HUD, fixture loopback; không phải exe): `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/001_2026-11-15_look-v003-lan-dau`, `…/002_2026-11-15_giam-cam`, `…/003_2026-11-15_chot-gia-tri-v004`. Phần lớn ảnh của ba lần này đã bị người dùng xóa trước đợt sắp xếp; chỉ còn ảnh sau của 002 và `SO-SANH_tran-1start` của 003 (xem `GHI-CHU.txt` từng thư mục).
- **Giá trị chốt (2026-11-15): người dùng chọn bộ ảnh v004** — key (1; 0,95; 0,87), saturation 10,5, temperature 4; bảng trên ghi đúng các giá trị này. Lịch sử trong ngày: lần đầu (key (1; 0,93; 0,8), saturation 12, temperature 7) bị nhận xét hơi cam; bản thử (key (1; 0,95; 0,87), saturation 9, temperature 3); bản v004 được chọn; bản v005 (key (1; 0,94; 0,83)) không chọn. Đo vùng sàn giữa sân trong ảnh `1start` (độ bão hòa HSV): trước 0,45 · lần đầu 0,56 · v004 0,49 · v005 0,52. Màu sàn phụ thuộc màu key nhiều hơn saturation/temperature của grading.
- Chưa kiểm tra: exe build, HUD trên nền mới, Bloom ở cảnh có fireball, hiệu năng ở Low. Bloom gần như không thấy trong 5 trạng thái đã chụp.

## Màu tường và khung sân — Arena colour v001 (2026-11-15, một phần của Mức 2)

Chỉ đổi `_BaseColor` của 5 vật liệu trong `Art/Arena/SchoolGym/Revision_v003/` cho cùng tông với ảnh nền menu (`Art/UI/RoomLobby_v001/Gym_Background.png`: tường be ấm, thép xanh dương) và để thẻ người chơi màu kem ở hai góc trên HUD nổi hơn. Smoothness, mesh, đèn, Volume, sàn, vạch, camera, HUD không đổi. Các vật liệu này dùng chung cho Low và High. [code + ảnh]

| Vật liệu | Dùng cho | Màu cũ | Màu mới |
|---|---|---|---|
| `Warm_Ivory_Plaster.mat` | Tường, mặt đỡ khán đài | (0,93; 0,88; 0,76) | (0,88; 0,74; 0,58) |
| `Ivory_Sills.mat` | Gờ/song/khung cửa sổ, cột tường, khung cửa, cầu thang giữa khán đài, tấm bảng rổ, viền và huy hiệu băng rôn, chụp đèn, **áo trắng của khán giả tĩnh** | (0,98; 0,95; 0,85) | (0,13; 0,36; 0,74) |
| `Blue_Steel_Rails.mat` | Lan can, dầm mái, hộp đèn | (0,055; 0,14; 0,28) | (0,08; 0,25; 0,58) |
| `School_Navy_Padding.mat` | Đệm chân tường và chân khán đài, chân khán giả tĩnh | (0,055; 0,16; 0,31) | (0,06; 0,2; 0,45) |
| `Outdoor_Daylight.mat` (Unlit) | Cảnh ngoài cửa sổ | (1; 1; 1) | (0,85; 0,85; 0,85) |

- Không đổi: `Flat_Coral_Border`, `Bleacher_Oak`, `Blue_Seats`, `School_Banner_Blue/Orange`, `Court_*`, sàn.
- **Hệ quả đã thấy trong ảnh** (vì không tách mesh): cầu thang giữa khán đài và khung cửa thành xanh; băng rôn xanh mất viền/huy hiệu trắng và lẫn vào khung xanh; băng rôn cam có viền xanh; khán giả tĩnh mặc áo trắng thành áo xanh nên khán đài ít màu hơn. Muốn tách riêng các phần này phải sinh lại mesh (Mức 3).
- **Đo trên ảnh `1start`** (vùng sau thẻ người chơi, độ sáng luma 0–255; thẻ kem khoảng 240): góc trên trái 165 → 135, góc trên phải 144 → 118; sàn giữa sân không đổi (224, 182, 114). Vùng đo lấy theo khung hình của công cụ chụp (16:9, không HUD); chưa đối chiếu với HUD thật trên exe.
- Phản chiếu trên sàn: reflection probe là cubemap bake sẵn theo tường cũ, không bake lại; trong 3 ảnh không thấy lệch màu rõ.
- **Quay về:** `git revert` commit "look: arena wall/trim colours to match menu backdrop" (hoặc đặt lại 5 màu cũ trong bảng).
- **Cảnh báo ghi đè:** `GymArenaPolishTools.Prepare` đặt lại tất cả màu vật liệu sân về hằng số trong tool; `HudSceneLookTools.Generate` đặt lại `School_Navy_Padding`, `Flat_Coral_Border` và các màu khác nó quản lý. Chạy một trong hai sẽ mất các màu trong bảng này.
- **Ảnh** (Editor Play Mode, render ngoài màn hình 1920×1080, có post-processing, không HUD, fixture loopback; không phải exe): `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/004_2026-11-15_tuong-khung-xanh-theo-menu` (`SO-SANH_tran-1start`, `SO-SANH_tran-3highflight`, `SO-SANH_tran-5items`; `nhap_1_*` là lần thử đầu: tường (0,86; 0,71; 0,54), khung (0,1; 0,3; 0,62), hơi tối).

### Ba mức đề xuất (chưa làm; chỉ làm khi người dùng ra lệnh cho đúng mức)

Tạo bản mới ở thư mục phiên bản mới (vd. `Art/Graphics/Lookdev_v003/`) rồi trỏ `Resources/GraphicsRefinement.asset` sang, không sửa đè v002. Mỗi mức phải có ảnh trước/sau theo [build-and-test.md](build-and-test.md).

| Mức | Nội dung | File đổi | Rủi ro chính |
|---|---|---|---|
| 1. Post-processing và đèn | White Balance ấm, tăng saturation/contrast, Bloom nhẹ, Vignette nhẹ (DoF: chưa bật); key vàng hơn, ambient ấm hơn. Làm mềm sọc nắng cần **ảnh cookie mới** (nền cao hơn, mép mờ rộng hơn) | Bản mới của `{Low,High}_Daylight.asset`, `{Low,High}_Colour.asset`; `GraphicsRefinement.asset` | Bloom làm lóa vạch trắng/UI thế giới; chi phí ở Low |
| 2. Vật liệu | Sàn bóng hơn, viền san hô, màu vạch, màu tường/đệm; vạch biên dày hơn | Bản mới `{Low,High}_Maple.mat`; các `.mat` trong `Revision_v003/` (dùng chung cho Low và High); `M1ArenaLayout.cs:45,47` | Tool sinh sân đặt lại màu nếu bị gọi; phản chiếu nhân vật thật cần kỹ thuật riêng |
| 3. Bối cảnh | Sinh lại bằng code ở `Revision_v004`: viền rộng có sọc, vạch dày, tường hai màu, cửa sổ cao và nhỏ hơn, khán đài bên (cookie và reflection sinh lại theo). **Blender:** rổ có vành và lưới, băng rôn có hình, khán giả tiền cảnh | Prefab sân mới (GUID mới, gắn vào scene trong Editor), asset Blender mới | Khán giả tiền cảnh trùng vùng HUD; tăng tam giác khi chưa có benchmark; tường bên là mặt va chạm của bóng, không được dịch |

## Bóng dễ nhìn — lần sửa 015 (2026-11-18)

Khảo sát trước đó: `Previews/Current/014_2026-11-18_khao-sat-bong`. Chỉ hình ảnh, cục bộ từng máy, suy ra từ `M0dBallSnapshot` đã đồng bộ; không đổi collider (Diameter 0,42 = hình), luật, dữ liệu mạng; protocol 5. Áp dụng như nhau cho Low và High. Quay về: revert commit mức 2. [code]

**Mức 2 — theo dõi khi bay** (`Scripts/M0d/M0dArena.cs`, hằng số đầu lớp; vẽ bằng shader Unlit trong suốt theo màu đỉnh `Resources/ItemPickupMarker`, không đổ/nhận bóng, ZWrite off; vật liệu tạo lúc chạy, không có asset mới):

| Phần | Thông số |
|---|---|
| Bóng đổ mềm (thay khối cầu đen dẹt 0,38 m) | đĩa mờ dần ra mép, y 0,012; sát đất: 1,35 × đường kính, alpha 0,6; cao ≥ 2 m trên mặt sàn: 0,8 ×, alpha 0,18 (nội suy tuyến tính theo độ cao đáy bóng) |
| Vệt bay | dài 1,3 m theo đường bóng đã hiển thị (gấp khúc theo nảy), rộng 0,26 → 0,03 m, alpha 1 → 0,7 (40 %) → 0 ở đuôi; màu đội người ném: slot trái #1E6FE0, slot phải #F26A1B (giống nhau trên hai máy). Không vệt khi đang cầm, chưa ném (`Kind=None`), tạm dừng, fireball, hoặc tốc độ < 0,3 m/s |
| Điểm rơi HIGH | vòng đường kính 1,1 m, dải màu đội (bán kính 0,35–0,47) + nền trong alpha 0,28, y 0,016. Hiện khi `Attack`, `Kind=High`, `WallBounces>0`, chưa chạm sàn; ẩn khi chạm sàn, bị cầm, trúng người (thành Free) hoặc dự đoán thất bại. Điểm từ `M0dBallRules.PredictFloorContact`: chạy chính `Step` trên bản sao snapshot (không người chơi), bước MaxStep/4, giải cung đạn trong bước cuối; tính lại mỗi revision snapshot |

Dự đoán có thể lệch khi: bóng trúng người trước khi chạm sàn (vòng biến mất), ô sàn bị co (M4c) dưới điểm rơi (không có vòng), bóng chạm tường thứ hai trong lúc rơi (đã tính, vì dùng `Step`), hoặc bóng hiển thị trễ 0,08 s so với authority (vòng đúng theo authority, bóng nhìn thấy theo sau). Kiểm tra: `LANDCHECK` trong VisualCapture b6highfall, sai số 0,000 m so với điểm chạm thật của authority. [code + Play Mode scripted]

**Mức 1 — phương án vật liệu (chưa chốt)**: `Art/Props/DodgeballVariants_v001/DD_Dodgeball_Variant{A,B,C}.mat` + `_BaseColor.png` mới (tô lại từ texture cherry, cùng UV/đường may; normal cherry dùng chung). URP Lit, smoothness 0,3 (cherry 0,48), emission = BaseColor × 1,3 (bloom sẵn có: threshold 1,25, intensity 0,3). A: đỏ cam #E23626 sọc vàng #FFC626 bản rộng (Style Concept 02); B: ngà #F6EEDE đường may navy #102552; C: xanh chanh #ACE822 đường may navy. Chọn bằng trường `BallVisualMaterialOverride` trong `Assets/M4c/BallSettings.asset` (để trống = vật liệu cherry của prefab). Vật liệu và texture cherry không đổi.

### Lần sửa 016 (2026-11-18): chốt bóng C, viền navy, mức 3

- **Bóng C** (xanh chanh, đường may navy) là vật liệu đang dùng: `BallVisualMaterialOverride` = `DD_Dodgeball_VariantC.mat`; emission giảm 1,3 → 0,3 để thân bóng không sáng gần bằng sàn. [code]
- **Viền navy #1D3363**: inverted hull: con của bóng dùng cùng mesh, scale 1,22, shader `Resources/BallOutline.shader` (Unlit, chỉ vẽ mặt sau, đục, không bóng đổ); 1 draw call. Hình nhìn thấy to hơn collider 22 % ở viền; collider không đổi. [code]
- **Mức 3** (suy ra từ `M0dBallSnapshot`, không đổi dữ liệu mạng): vòng chờ nhặt đường kính 1,25 m khi bóng `Free` và nằm sàn (`Grounded`). Có cửa sổ PICKUP thì vòng mang màu bên được nhặt (`Loop.ReceiverSlot`, khớp pill HUD), dải ngoài đếm giờ theo `PickupRemaining/PickupSeconds`, chạy theo chiều kim đồng hồ từ phía xa sân, phần đã hết còn alpha 0,22. Không có cửa sổ thì vòng ngà đầy đủ. Bóng `Free` (không gây sát thương) được làm nhạt: BaseColor × 0,8, emission × 0,35 (MaterialPropertyBlock), và không có vệt. Vệt chỉ hiện cho bóng `Attack` còn `CanDamage`. [code]
- **Sửa màu đỉnh**: project chạy không gian màu Linear, nên màu đỉnh (vệt, vòng điểm rơi, vòng chờ nhặt, bóng đổ) phải đổi sang linear trước khi ghi; ở lần 015 màu bị bạc đi (cam gần trùng sàn, xanh thành xanh da trời). [code]
- Tương phản (High, 1920×1080): viền/sàn 2,52–5,52:1; thân C/vạch đỏ ΔE 79–94 (cherry 20–29). Thân C với lựu đạn keo ΔE 23 (cùng xanh lá; phân biệt bằng viền navy và vòng ngà-navy của vật phẩm). Ảnh: `Previews/Current/016_2026-11-18_bong-c-trang-thai`. Quay về: revert commit mức 3 / commit chốt C; đặt override về trống = bóng cherry.
