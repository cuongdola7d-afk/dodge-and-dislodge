# Giao diện: menu, Play, Room Lobby, HUD

Đường dẫn code tính từ `Dodge&Dislodge/Assets/`. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.

## Chung

- UI Toolkit. Frontend: `M6a/UI/Frontend.uxml` + `Scripts/M6a/M6aFrontend*.cs`. HUD trận: `M6b/UI/Match.uxml` + `Match.uss` + `Scripts/M6b/M6bMatchUi.cs`. [code]
- Panel tham chiếu 1920×1080, mục tiêu 60 FPS (được kiểm trong `Editor/M6bProjectTools.cs` `Validate`). [code]
- Ảnh tham chiếu concept: `Dodge&Dislodge/docs/art-reference/` (main-menu, lobby, `m6b/` gameplay-hud, round-end, match-end). [code: file tồn tại]

## Main menu và CHARACTER

- CHARACTER có ba tab HAIR / OUTFIT / ACCESSORIES; preview là nhân vật Unity thật (`M6aLobbyPreview`), kéo để xoay, RESET VIEW. Nền `Resources/CharacterUI/LockerRoom.png`. Style `Character.uss`. [docs; file code]
- Kiểm tra: menu `Dodge & Dislodge/…/Current Main Menu` (`Editor/MainMenuLiveCheck.cs`) và `Current Character UI` (`Editor/CharacterLiveChecks.cs`). [code]

## PLAY UI v001

- `M6a/UI/Play.uss`, ảnh `Resources/PlayUI/CreateRoom.png`, `JoinRoom.png`; công cụ `Editor/PlayUiTools.cs`, `PlayUiChecks.cs`. Phong cách khớp Room Lobby. [code: file]

## Room Lobby v003

- Ô trống dùng silhouette phẳng (`Art/UI/RoomLobby_v001/OpenSlotSilhouette.png`, giữ đường dẫn v001 để giữ GUID) và animation chờ (`Lobby_*.anim`, `M6aLobbyKinematics`). Nút rời `LeaveArrow.png`. Style tập trung ở `Resources/RoomLobbyStyle.asset`. [code: file; docs: mô tả]
- Lobby hiển thị outfit/tóc/phụ kiện đối thủ từ mạng (`Scripts/M6a/M6aRoomPresenter.cs:57`, `Scripts/M6a/M6aFrontend.Lobby.cs:63`); phụ kiện từ protocol 5, đã code, chưa test runtime. [code]
- Công cụ: `Editor/RoomLobbyTools.cs`, `RoomLobbyMotionTools.cs`, `RoomLobbyChecks` (Play Mode). Prepare chỉ chạy trong bản sao project. [code: file; docs: quy tắc]
- Lỗi thời trong archive: mục Room Lobby v001 nói lobby "không có dữ liệu cosmetic qua mạng" — không còn đúng.

## HUD trận — Gym HUD v003 + typography v001

Kích thước thực tế trong `M6b/UI/Match.uss` [code]:

| Phần tử | Giá trị | Dòng |
|---|---|---|
| Scoreboard | rộng 384 | `:125` |
| Score paper | cao 100 | `:128` |
| Hàng | 24 / 38 / 20, cỡ chữ 27 / 58 / 19 | `:129-133` |
| Inventory | 316 × 136 | `:136` |
| Dash | 90 × 108 (rule cũ 136×100 ở `:105` bị ghi đè, nên xóa) | `:141` |

- **Font:** `Art/UI/Fonts/Baloo2/Baloo2-ExtraBold.ttf` (GUID `2699e1051a848bf41a4fb87be712d714`) qua `Resources/HudStyle` → `HeadingFont`; dùng cho tỉ số, tên, NEXT SHRINK, YOUR PICKUP, DASH/READY, CHARGE, countdown. Không thêm bold giả; tracking 0. Có glyph tiếng Việt (được kiểm trong `SessionFlowProductionTools.Run`). [code]
- **Tên trên đầu:** `Scripts/M6b/M6bPlayerNameTags.cs`, chữ đen, viền ngà 0,35 (`:21`). [code]
- **Debug rig:** tắt mặc định; **F11** bật/tắt trong Editor/Development, hoặc `-dd-rig-debug 1` (`Scripts/M1/M1CharacterDebug.cs:9,16`). F9 là override debug local, không ghi save/mạng. [code: F11/flag; docs: F9]
- **Chụp màn hình debug:** **F12** trong Editor/Development build (`Scripts/M6b/M6bDebugCapture.cs`); chi tiết ở [build-and-test.md](build-and-test.md). Phím debug đã dùng: F8 (đo hiệu năng), F9/F10 (tóc), F11 (rig). [code]
- Ô tỉ số, ô thời gian, khung avatar: người dùng đã duyệt, không đổi khi không được yêu cầu. Avatar `MalePortrait.png`/`FemalePortrait.png` sinh bằng `Editor/HudArtTools.cs` `GeneratePortraits`. [docs]
- Kiểm tra Editor: `M6bPresentationChecks`, `HudTextRasterChecks`. `Scripts/M6b/M6bHairHudChecks.cs` **không phải** công cụ Editor: nó là partial runtime của `M6bSessionFlowTrial` (chỉ có trong Editor/Development build), chạy trong lượt thử SessionFlow hai tiến trình. [code: file]
