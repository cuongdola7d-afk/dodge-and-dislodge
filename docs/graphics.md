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
| **Refinement (Lookdev v002)** — mặc định | `Resources/GraphicsRefinement.asset` (`Enabled: 1`) → `Art/Graphics/Lookdev_v002/{Low,High}_Daylight.asset` | luôn, trừ khi `-dd-graphics-look previous` | Low 2,3 / 0,42 · High 2,3 / 0,5, màu key (1; 0,94; 0,85) |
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

## Hiện trạng màu sắc và ánh sáng trận đấu (khảo sát 2026-11-15, chỉ đọc code/asset)

Ảnh tham chiếu: `F:/Dodge&Dislodge/DodgeDislodge_Art/Preferences/Style Concept 02_ High school gym showdown.png` (chỉ lấy màu, ánh sáng, bối cảnh; nhân vật theo model hiện tại) và `Dodge&Dislodge/docs/art-reference/m6b/gameplay-hud.png` (cùng phòng gym, nhân vật tròn). Giá trị dưới đây là của profile mặc định (Refinement / Lookdev v002). [code]

| Phần | Hiện trạng | Nguồn |
|---|---|---|
| Đèn key | Một Directional realtime, bóng mềm. Lúc chạy: 2,3; màu (1; 0,94; 0,85); góc (43°, 170°); shadow 0,42 Low / 0,5 High. Giá trị lưu trong scene (1,4; shadow 0,32) bị ghi đè lúc chạy | `Scenes/M6bFrontend.unity:1003-1040`; `Art/Graphics/Lookdev_v002/{Low,High}_Daylight.asset`; `Scripts/M1/M1ToyLook.cs:52-56` |
| Đèn fill | "Gym soft sky fill": Directional không bóng tạo bằng code; (1; 0,93; 0,83), 0,55 | `Scripts/M6b/M6bGraphics.cs:80-85,108`; `Resources/GraphicsRefinement.asset` |
| Sọc nắng | Cookie trên đèn key: `Art/Arena/SchoolGym/Revision_v003/Daylight_WindowCookie_512.png`, chiếu 44×42 m từ (0, 12, 0). Nền 0,60, trong 9 ô cửa 1,0; ảnh sinh bằng code. Không phải bóng đổ của cửa sổ | `M1ToyLook.cs:53-54`; `Editor/GymArenaPolishTools.cs` `ConfigureDaylight` |
| Ambient / phản chiếu | Trilight ghi đè lúc chạy (sky 0,7; 0,78; 0,89). Một reflection probe trong prefab sân, box 42×20×48, cường độ 0,6, 128 px, cubemap `Lookdev_v002/Gym_Reflection.exr`. Không lightmap bake, không point/spot | `High_Daylight.asset`; `SchoolGym_v003.prefab`; `M6bGraphics.cs:109` |
| Volume | Một Volume global tạo bằng code (priority 30), profile `Art/Graphics/Refinement_v001/{Low,High}_Colour.asset`: postExposure 0,1; contrast 10; saturation 6; White Balance 0/0; Tonemapping Neutral. **Không có Bloom, Vignette, DoF** | `M6bGraphics.cs:75-79,103` |
| Pipeline | Low: `Revision_v003/Gym_PC_RPAsset.asset` + `Settings/PC_Renderer.asset`, MSAA 1×. High: `LowHigh_v001/High_Pipeline.asset` + `High_Renderer.asset` (SSAO), MSAA 4×. Cả hai: HDR bật, shadow 4096 / 110 m / 4 cascade, grading LDR LUT 32. Màu Linear | asset pipeline; `ProjectSettings/ProjectSettings.asset` |
| Sàn | `Lookdev_v002/{Low,High}_Maple.mat` thay cho `Maple_Satin_Clearcoat.mat`: `Refinement_v001/Honey_Maple_1024.png`, smoothness 0,66, spec 0,1; mesh một tấm `ContinuousFloor.asset` | `Resources/GraphicsRefinement.asset` (Surfaces) |
| Viền sân | `Flat_Coral_Border.mat` (0,91; 0,25; 0,19); dải phẳng rộng 0,4 m, không vạch sọc; mesh `GymBatch_0` | prefab sân |
| Vạch kẻ | Trang trí: mesh `GymBatch_1/2/3`, rộng 0,13–0,15 m, `Court_Blue/Orange/White.mat`. Vạch biên và vạch giữa: hình hộp trong scene rộng 0,07 m | prefab sân; `Scripts/M1/M1ArenaLayout.cs:45,47` |
| Tường, cửa sổ | `Warm_Ivory_Plaster.mat` (0,93; 0,88; 0,76); đệm navy cao 2 m `School_Navy_Padding.mat`; 9 ô cửa tường sau + 7 ô mỗi tường bên, mỗi ô khoảng 3,65×4,8 m; cảnh ngoài `Outdoor_Daylight.mat` (Unlit) | prefab sân |
| Khán đài, khán giả, băng rôn | Chỉ phía sau: 5 bậc gỗ, ghế xanh, khán giả hình cầu/hộp + `M1Crowd` 96 ghế. Băng rôn là hình hộp màu trơn. **Không có rổ bóng** (chỉ tấm bảng hình hộp), không khán đài bên, không khán giả tiền cảnh | prefab sân |
| Bóng | `Art/Props/DodgeballCherry_v001/DD_Dodgeball_Cherry_v001.prefab`, đường kính 0,42 m; vệt là `LineRenderer` 0,07 → 0,015 m, dài 0,25 m (LOW) / 0,6 m (HIGH) | `M4c/BallSettings.asset`; `Scripts/M0d/M0dArena.cs:132-135,201-204` |
| Vật phẩm | `Resources/SupportItems/DD_Healpack`, `DD_PowerGlove`, `DD_GlueGrenade`; bán kính 0,25 m; vòng dưới chân, tia lóe, nhấp nhô 0,03 m | `M4b/UtilitySettings.asset:19`; `Scripts/M4b/M4bGroundItemEffect.cs` |

**Sinh bằng code:** toàn bộ sân (`SchoolGym_v003.prefab`, các `GymBatch_N.asset`, tường, texture sàn, cookie, cảnh ngoài cửa sổ) do `Editor/GymArenaPolishTools.cs` `Prepare()` dựng từ hình hộp và dải mesh; không có nguồn Blender cho sân. Màu `.mat` hiện hành khớp `Editor/HudSceneLookTools.cs`, khác hằng số trong `GymArenaPolishTools`. Đổi màu chỉ cần sửa `.mat`; đổi bề rộng viền, vạch sọc, độ dày vạch trang trí hay hình tường phải sinh lại mesh. Các tool này ghi đè hình ảnh/scene nếu bị gọi: xem bảng cảnh báo trong [../CLAUDE.md](../CLAUDE.md).

Chưa đọc: giá trị `Low_Colour.asset` so với High; vật liệu bên trong prefab bóng và vật phẩm; `CrowdTools`, `GymArenaTools`, `GymArenaRevisionTools`, `CherryBallTools`, `SupportItemsTools`.

### Ba mức đề xuất (chưa làm; chỉ làm khi người dùng ra lệnh cho đúng mức)

Tạo bản mới ở thư mục phiên bản mới (vd. `Art/Graphics/Lookdev_v003/`) rồi trỏ `Resources/GraphicsRefinement.asset` sang, không sửa đè v002. Mỗi mức phải có ảnh trước/sau theo [build-and-test.md](build-and-test.md).

| Mức | Nội dung | File đổi | Rủi ro chính |
|---|---|---|---|
| 1. Post-processing và đèn | White Balance ấm, tăng saturation/contrast, Bloom nhẹ, Vignette nhẹ (DoF: chưa bật); key vàng hơn, ambient ấm hơn. Làm mềm sọc nắng cần **ảnh cookie mới** (nền cao hơn, mép mờ rộng hơn) | Bản mới của `{Low,High}_Daylight.asset`, `{Low,High}_Colour.asset`; `GraphicsRefinement.asset` | Bloom làm lóa vạch trắng/UI thế giới; chi phí ở Low |
| 2. Vật liệu | Sàn bóng hơn, viền san hô, màu vạch, màu tường/đệm; vạch biên dày hơn | Bản mới `{Low,High}_Maple.mat`; các `.mat` trong `Revision_v003/` (dùng chung cho Low và High); `M1ArenaLayout.cs:45,47` | Tool sinh sân đặt lại màu nếu bị gọi; phản chiếu nhân vật thật cần kỹ thuật riêng |
| 3. Bối cảnh | Sinh lại bằng code ở `Revision_v004`: viền rộng có sọc, vạch dày, tường hai màu, cửa sổ cao và nhỏ hơn, khán đài bên (cookie và reflection sinh lại theo). **Blender:** rổ có vành và lưới, băng rôn có hình, khán giả tiền cảnh | Prefab sân mới (GUID mới, gắn vào scene trong Editor), asset Blender mới | Khán giả tiền cảnh trùng vùng HUD; tăng tam giác khi chưa có benchmark; tường bên là mặt va chạm của bóng, không được dịch |
