# Giao diện: menu, Play, Room Lobby, HUD

Đường dẫn code tính từ `Dodge&Dislodge/Assets/`. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.

## Chung

- UI Toolkit. Frontend: `M6a/UI/Frontend.uxml` + `Scripts/M6a/M6aFrontend*.cs`. HUD trận: `M6b/UI/Match.uxml` + `Match.uss` + `Scripts/M6b/M6bMatchUi.cs`. [code]
- Panel tham chiếu 1920×1080, mục tiêu 60 FPS (được kiểm trong `Editor/M6bProjectTools.cs` `Validate`). [code]
- Ảnh tham chiếu concept: `Dodge&Dislodge/docs/art-reference/` (main-menu, lobby, `m6b/` gameplay-hud, round-end, match-end). [code: file tồn tại]

## Main menu và CHARACTER

- CHARACTER có ba tab HAIR / OUTFIT / ACCESSORIES; preview là nhân vật Unity thật (`M6aLobbyPreview`), kéo chuột để xoay, nút RESET VIEW căn giữa dưới nhân vật (lần sửa 019 đã bỏ hai nút ◀ và ▶, bật cử động idle tại chỗ giống Room Lobby, sửa bóng đổ mềm dưới chân, bỏ dòng "Saved look · Drag to rotate", sửa viền công tắc MALE/FEMALE + chân dung 3D đầu nữ không băng đô + trạng thái nút APPLY; chi tiết ở mục "Lần sửa 019" cuối file). Nền `Resources/CharacterUI/LockerRoom.png`. Style `Character.uss`. [code]
- Kiểm tra: menu `Dodge & Dislodge/…/Current Main Menu` (`Editor/MainMenuLiveCheck.cs`) và `Current Character UI` (`Editor/CharacterLiveChecks.cs`), `Temp/OverlayCapture.request` (`char-*`). [code]

## PLAY UI v001

- `M6a/UI/Play.uss`, ảnh `Resources/PlayUI/CreateRoom.png`, `JoinRoom.png`; công cụ `Editor/PlayUiTools.cs`, `PlayUiChecks.cs`. Phong cách khớp Room Lobby. [code: file]

## Room Lobby v003

- Ô trống dùng silhouette phẳng (`Art/UI/RoomLobby_v001/OpenSlotSilhouette.png`, giữ đường dẫn v001 để giữ GUID) và animation chờ (`Lobby_*.anim`, `M6aLobbyKinematics`). Nút rời `LeaveArrow.png`. Style tập trung ở `Resources/RoomLobbyStyle.asset`. [code: file; docs: mô tả]
- Lobby hiển thị outfit/tóc/phụ kiện đối thủ từ mạng (`Scripts/M6a/M6aRoomPresenter.cs:57`, `Scripts/M6a/M6aFrontend.Lobby.cs:63`); phụ kiện từ protocol 5, đã code, chưa test runtime. [code]
- Công cụ: `Editor/RoomLobbyTools.cs`, `RoomLobbyMotionTools.cs`, `RoomLobbyChecks` (Play Mode). Prepare chỉ chạy trong bản sao project. [code: file; docs: quy tắc]
- Lỗi thời trong archive: mục Room Lobby v001 nói lobby "không có dữ liệu cosmetic qua mạng" — không còn đúng.

## HUD trận — HUD v004 (lần sửa 009, 2026-11-17)

Giữ nguyên từ v003: ô tỉ số, đồng hồ, pill NEXT SHRINK, vòng stamina, nhãn CHARGE. Mọi số đo là px ở độ phân giải tham chiếu 1920×1080 (PanelSettings `M6a/FrontendPanel.asset`: Scale With Screen Size, match 0,5), khối `/* HUD v004 */` trong `M6b/UI/Match.uss:156-221` [code]. Không đổi dữ liệu mạng; protocol vẫn 5.

| Phần | Thiết kế | Nguồn |
|---|---|---|
| Khung "3D" dùng chung (class `d3`) | Không viền tối. Mặt kem `#FFF8EC`; dải sáng trong mép trên trắng 95 % 4px; dải tối trong mép dưới rgba(176,146,104,.28) 7px; gờ đáy `#D9C7A6` 6px; bóng đổ 9-slice `Art/UI/GymHud_v004/HudShadow.png` (đen ~35 %, blur 18px, lệch xuống ~7px). Ba lớp được chèn bằng `M6bHudShapes.Decorate`; bo góc qua class `d3-r22/24/27/31/34` | `Match.uss:160-169`, `Scripts/M6b/M6bHudShapes.cs`, `tools/art/hud_v004_shadow.py` |
| Thẻ người chơi | Ô chân dung 112×112 (+ gờ 6), bo 27; lòng ô lõm màu đội (xanh `#CFE2FF` trái, cam `#FFDCC2` phải). Pill tim 200×68 chui 26px dưới mép ô. Không còn tên dưới thẻ | `Match.uss:172-191`, `Match.uxml` |
| Chân dung | Ảnh vẽ sẵn theo kiểu tóc (`Resources/HudPortraits.asset` → `Art/UI/Portraits_v001/<hairId>.png`), chọn theo `HairId` + giới của người ở slot đó (đọc từ `M0aCapsule`, đã đồng bộ); thiếu ảnh → tóc mặc định của giới đó. Ảnh 124px, đáy trùng đáy lòng ô, dịch 6px về phía mặt; trái giữ nguyên (quay phải), phải lật ngang (`scale: -1 1`). Khung cắt mép dưới, đỉnh tóc được nhô tối đa 10px. Quy trình ảnh: [art-pipeline.md](art-pipeline.md#chân-dung-hud) | `M6bHudPresentation.RenderPortrait`, `M6bHudPortraits.cs`, `Match.uss:180-184` |
| Tim | Vector (`M6bHeart`, Painter2D), đặc, không viền, không điểm chói, gradient trên→dưới: xanh `#3E8BF2→#1F63D0` (trái), đỏ `#FF5A4C→#E03A30` (phải); mất máu: tim nảy 1,4 lần trong 0,13 s rồi thành kem xám `#E6DCC8`. Không nảy khi sang round mới | `M6bHudShapes.cs`, `M6bHudPresentation.RenderHearts`, `Match.uss:190-191` |
| Q/E | Khung 3D 226×114, hai ô 112 + vạch ngăn 2px; phím nhỏ navy `#1D3363`, gờ `#0B1630`, đặt đè mép trên; icon 3D cũ (HudStyle Heal/Glove/Glue); ô trống: vòng nét đứt 58px, nét 4px rgba(22,38,74,.22) (`M6bDashedRing`) | `Match.uss:193-201` |
| Trạng thái vật phẩm | HEALING / GLOVE READY / IN GLUE trong khung 3D phía trên Q/E | `Match.uss:204-205` |
| Pill bóng | Khung 3D cao 68 (+6), rộng theo chữ, vòng trong 4px: xanh `#1E6FE0` lượt mình, cam `#F26A1B` lượt đối phương, navy trung tính; icon bóng 50px; số giây cùng màu vòng; 3 giây cuối nháy (opacity 0,55) | `M6bMatchUi.BallStatus`, `M6bHudPresentation.RenderBall`, `Match.uss:208-215` |
| Nút menu | Tròn 76px, nền rgba(22,38,74,.62), viền trắng mờ, bánh răng trắng (`M6bGear`), phím nhỏ "ESC" góc trên trái; giữ id `match-menu` (bấm nút hoặc Esc mở menu như cũ) | `Match.uss:218-221` |
| Font | Mọi chữ trên HUD dùng `Baloo2-ExtraBold` (`HudStyle.HeadingFont`, GUID `2699e1051a848bf41a4fb87be712d714`), tracking 0, không bold giả. CHARGE giữ cách áp font cũ. Menu/overlay không đổi | `M6bHudPresentation.ApplyHudFonts` |
| Đã bỏ | Tên dưới thẻ, tên trên đầu (`M6bPlayerNameTags.cs` đã xóa; nhãn IMGUI `M0aCapsule.OnGUI` bị chặn qua `M6bMatchUi.HidesCapsuleNameTag`), thẻ DASH (phím C vẫn hoạt động), pill "ESC MENU" | `M0aCapsule.cs:124`, `M6bMatchUi.cs:32` |

**Pill bóng — ánh xạ trạng thái** (`M6bMatchUi.BallStatus`) [code]:

| Điều kiện (theo thứ tự ưu tiên) | Chữ v003 | Chữ v004 | Vòng |
|---|---|---|---|
| Chưa vào Playing | GET READY | GET READY | navy |
| Đang chọn chỗ đặt keo | GLUE: LEFT CLICK TO PLACE • RIGHT CLICK TO CANCEL | LMB PLACE • RMB CANCEL | navy |
| Mình cầm bóng | THROW IN Ns | THROW IN **Ns** | xanh |
| Đối phương cầm bóng | OPPONENT HOLDING THE BALL | OPPONENT'S BALL | cam |
| Mình nhặt được bóng ngay | F  PICK UP (• Ns) | phím **F** + PICK UP (**Ns** khi cửa sổ nhặt đã chạy) | xanh |
| Quyền điều khiển của mình / đối phương | YOUR / OPPONENT CONTROL • Ns | THROW IN **Ns** / OPPONENT'S BALL | xanh / cam |
| Cửa sổ nhặt đang chạy | YOUR / OPPONENT PICKUP • Ns (• WAITING) | PICKUP **Ns** (bỏ "WAITING") | xanh / cam |
| Nhặt được vật phẩm | F  PICK UP UTILITY | phím **F** + PICK UP ITEM | xanh |
| Còn lại | YOUR BALL • WAIT FOR PICKUP / OPPONENT'S BALL | YOUR BALL / OPPONENT'S BALL | xanh / cam |

- **Ảnh trước/sau:** `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/009_2026-11-17_hud-moi` (`SO-SANH_hud-1start`, `SO-SANH_hud-3highflight`, `SO-SANH_hud-5items`), chụp bằng `VisualCapture ... hud` (Editor Play Mode, HUD production ghép lên ảnh camera, 1920×1080, có post-processing). [code + ảnh]
- **Quay về:** `git revert` commit HUD của lần 009 (xem CURRENT.md). Ảnh cũ `HudStyle.MalePortrait/FemalePortrait`, `BlueHeart/CoralHeart/EmptyHeart` vẫn còn trong `Art/UI/GymHud_v003/`, HUD không dùng nữa.
- **Debug rig:** tắt mặc định; **F11** bật/tắt trong Editor/Development, hoặc `-dd-rig-debug 1` (`Scripts/M1/M1CharacterDebug.cs:9,16`). F9 là override debug local, không ghi save/mạng. [code: F11/flag; docs: F9]
- **Chụp màn hình debug:** **F12** trong Editor/Development build (`Scripts/M6b/M6bDebugCapture.cs`); chi tiết ở [build-and-test.md](build-and-test.md). Phím debug đã dùng: F8 (đo hiệu năng), F9/F10 (tóc), F11 (rig). [code]
- Ô tỉ số, ô thời gian: người dùng đã duyệt, không đổi khi không được yêu cầu. Chân dung HUD v004: ảnh vẽ sẵn theo kiểu tóc (trên); `Editor/HudArtTools.cs` (sinh `MalePortrait`/`FemalePortrait` cũ) **không chạy** — nó ghi đè `HudStyle`. [code]
- Kiểm tra: `M6bPresentationChecks`; bộ HUD `-dd-male-check hud` (`HudGameplayChecks` + `HudTextRasterChecks`, chạy batchmode qua `M1MaleGameplayChecks.RunJumpResponseBatch` — **ghi tạm prefab fixture và `DefaultNetworkPrefabs.asset`**, nên chạy trên bản sao project). `Scripts/M6b/M6bHairHudChecks.cs` **không phải** công cụ Editor: nó là partial runtime của `M6bSessionFlowTrial` (chỉ có trong Editor/Development build), chạy trong lượt thử SessionFlow hai tiến trình. [code: file]

## Overlay trong trận và Settings — Overlay v002 (lần sửa 010, 2026-11-17)

Làm theo ảnh tham chiếu trong `F:/Dodge&Dislodge/DodgeDislodge_Art/Preferences`: "Live Match Menu Over Indoor Gym.png", "Leave match confirmation modal.png", "Match complete_ PlayerOne wins 3–1.png", "Warm Gym Settings Interface.png". Không đổi luật chơi, dữ liệu mạng; protocol 5. Khối `/* Overlays v002 */` cuối `M6b/UI/Match.uss`; Settings: `Scripts/M6b/M6bSettingsView.cs` + `Resources/UI/SettingsView.uss`; lưu/áp dụng: `Scripts/M6b/M6bUserSettings.cs`. [code]

| Phần | Thiết kế |
|---|---|
| Thẻ chung | Nền kem rgb(255,248,236), viền navy rgb(16,37,82) 6px, bo 44px. Phía sau chỉ **làm tối** (rgba(8,18,40,.5)), không làm mờ. Mọi chữ overlay Baloo 2 ExtraBold. |
| Nút | Xanh chính rgb(22,166,240), đỏ nguy hiểm rgb(226,64,38), viền navy (LEAVE ROOM), nút chữ (SETTINGS navy, LEAVE MATCH đỏ). Mũi tên ▶ cam (`M6bTriangle`) hiện cạnh nút đang được chọn (focus; rê chuột cũng chọn). |
| Match Menu | MATCH MENU / The match is still live. / KEEP PLAYING · SETTINGS · LEAVE MATCH / phím **ESC** + Resume |
| Leave | Icon cảnh báo vẽ vector (`M6bWarning`), LEAVE MATCH? / You will forfeit this match. / Your opponent wins. / KEEP PLAYING + FORFEIT & LEAVE cạnh nhau / **ESC** Keep playing |
| Victory | Phần nhô trên thẻ chứa cúp (`M6bTrophy`), pill navy chữ trắng, MATCH COMPLETE, ô điểm nền kem đậm (tên + điểm màu đội xanh rgb(30,111,224) / cam rgb(242,106,27)), dòng nhỏ FINAL SCORE (hoặc lý do kết thúc), PLAY AGAIN + LEAVE ROOM, pill REMATCH n/m. **Bỏ** "Both players must choose Play Again." |
| Defeat / Draw | Như Victory, không cúp, pill xám xanh rgb(91,107,134); Defeat thêm "Good game!" |
| Round Won / Lost | Pill tiêu đề (navy / xám xanh), "Round N complete", ô điểm số, chip nhỏ "NEXT ROUND IN N" (không giống nút) |
| Không đổi nội dung | Get Ready, Reconnecting, Connection restored, Connection lost, Leaving room: chỉ nhận kiểu thẻ/font mới |

**Settings** (dùng chung menu chính và trong trận; trong trận không có mục MENU, có dòng "The match is still live.", nút BACK về Match Menu, Esc cũng về Match Menu). Thay đổi áp dụng ngay và lưu PlayerPrefs; không có APPLY, không có CONTROLS (làm sau). [code]

| Mục | Lựa chọn | Lưu ở (PlayerPrefs) |
|---|---|---|
| Master Volume | slider 0–100 % | `dd.m6a.volume` (khóa cũ) |
| Background Slideshow (chỉ menu chính) | ON/OFF | `dd.m6a.slideshow` (khóa cũ) |
| Window Mode | Fullscreen (FullScreenWindow) / Windowed | `dd.settings.windowed` — chỉ lưu khi bấm KEEP |
| Resolution | danh sách `Screen.resolutions` (W×H, không trùng) | `dd.settings.width`, `dd.settings.height` — chỉ lưu khi KEEP |
| Quality | Low / High | `dd.m6b.graphics` (khóa của `M6bGraphics`) |
| VSync | On / Off | `dd.settings.vsync` |
| FPS Limit | 30 / 60 / 120 / Unlimited | `dd.settings.fps` (0 = không giới hạn) |

- Đổi Window Mode/Resolution: áp dụng ngay, hỏi **KEEP THESE SETTINGS?** đếm ngược 10 s (KEEP / REVERT); hết giờ hoặc rời màn Settings thì tự quay về. Khởi động Player: nếu đã lưu và khác hiện tại thì áp dụng lại (`M6bUserSettings.ApplyStartup`, gọi trong `M6aPerformance.Awake`).
- VSync On = đồng bộ màn hình (ước số khi FPS chia hết tần số, nếu không thì mỗi khung); Off = `vSyncCount 0` + giới hạn FPS. Khi chưa chọn gì, chính sách cũ của theme vẫn giữ (60 FPS, VSync chỉ khi chia hết). Tham số `-dd-fps`/`-dd-vsync` (kiểm tra) được ưu tiên.
- RESET: âm lượng 100 %, slideshow ON, Low, VSync/FPS theo theme, Fullscreen ở độ phân giải gốc (đổi màn hình thì vẫn hỏi KEEP).
- Control tự vẽ (không dùng dropdown xám của Unity): `M6bSettingSlider`, `M6bSettingToggle`, `M6bSettingChoice` (danh sách bật lên trong lớp `dd-popup-layer`); phím ←/→ chỉnh slider/lựa chọn, Enter/Space mở danh sách/bật tắt.
- Ảnh: `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/010_2026-11-17_overlay-moi` (`SO-SANH_overlay-*`; Match Menu, Leave, Victory, Settings có cột THAM CHIẾU). Kiểm tra: `Temp/SettingsCheck.request`, ảnh: `Temp/OverlayCapture.request` ([build-and-test.md](build-and-test.md)).

### Lần sửa 011 (2026-11-17): sát ảnh tham chiếu hơn

Chỉ đổi hình; không đổi logic, dữ liệu mạng (protocol 5). [code]

- **Số điểm** (Victory, Defeat, Round Won/Lost): chữ số 128 → **192 px**, đậm thêm bằng viền chữ cùng màu đội 2,5 px (`.result-number`, màu viền đặt trong `M6bHudPresentation`). Gạch giữa là **thanh navy bo tròn 72×30 px** (`.result-divider`, nay là VisualElement). FINAL SCORE nằm giữa đáy ô điểm, dưới thanh (`position: absolute`). Thẻ kết quả rộng 840 px.
- **Cúp Victory** (`M6bTrophy`): tia dài khoảng gấp đôi, nét 8,5 (thiết kế), xanh rgb(30,156,244) phía trên, cam rgb(250,146,28) phía dưới, vươn ra ngoài phần nhô (phần nhô rộng 360 px).
- **Settings**: dải kem chạy hết chiều ngang đáy màn hình (`M6bSettingsStrip`, cao 132 px, mép trên cong nhẹ, nét navy 6 px), BACK (tam giác cam + chữ, không khung) bên trái, RESET bên phải. Tiêu đề AUDIO / MENU / DISPLAY 52 → **66 px** + viền chữ navy 2 px. Áp dụng cho cả menu chính và trong trận.
- 1280×720: panel scale theo 1920×1080 (match 0,5), cùng tỉ lệ 16:9 nên bố cục chỉ thu nhỏ; công cụ chụp có thêm shot `<shot>-720p` và kiểm tra bố cục tự động (chữ không vừa một dòng, thẻ ra ngoài màn hình).
- Còn khác tham chiếu: chỉ làm tối (không làm mờ), không tua rua, không APPLY/CONTROLS, Music/SFX, UI Animations; bỏ dòng "Both players…" (quyết định lần 010). Mép trên của dải đáy là đường cong vẽ vector đơn giản. Chữ số dùng Baloo 2 ExtraBold làm đậm thêm bằng viền, không phải mặt chữ Black như trong tranh. Cúp vẽ vector, không có độ bóng.
- Ảnh: `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/011_2026-11-17_overlay-sat-tham-chieu` (Victory và Settings có cột THAM CHIẾU; thêm bản `-720p`).

### Lần sửa 012 (2026-11-17): Controls, các màn kết nối, Get Ready — Overlay v003

Chỉ hình ảnh và một màn chỉ-xem; không đổi luật chơi, dữ liệu mạng (protocol 5), hành vi nút. Tham chiếu: "Keyboard and mouse controls guide.png", "Reconnecting match pause overlay.png", "Connection lost recovery dialog.png", "Connection restored three-second countdown.png". Khối `/* Overlays v003 */` cuối `M6b/UI/Match.uss`; Controls: `Scripts/M6b/M6bControlsView.cs` + `Resources/UI/SettingsView.uss`. [code]

- **Controls**: nút CONTROLS (icon tay cầm + mũi tên) cuối thẻ DISPLAY của Settings, cả menu chính và trong trận. Mở màn Controls trong cùng lớp Settings (trang Settings ẩn đi); BACK hoặc Esc quay về Settings, focus về nút CONTROLS. Tiêu đề pill CONTROLS (không tua rua) + pill phụ KEYBOARD & MOUSE, thẻ MOVEMENT và ACTIONS, dải kem đáy có BACK. Chỉ để xem, chưa đổi phím.
- Phím trên màn Controls (nguồn là code, cũng là bảng "Phím" ở [gameplay.md](gameplay.md)):

| Thẻ | Hành động | Phím | Nguồn [code] |
|---|---|---|---|
| MOVEMENT | Move | W A S D | `Scripts/M1/M1Movement.cs:22` |
| | Aim | icon chuột có mũi tên | `Scripts/M2/M2Prototype.cs:71` (`M1Prototype.TryAim`), `Scripts/M4b/M4bPrototype.cs:53,68` |
| | Sprint | SHIFT | `M1Movement.cs:22` |
| | Crouch | CTRL | `M1Movement.cs:153` |
| | Jump | SPACE | `M1Movement.cs:154` |
| | Dash | C | `Scripts/M1/M1CameraControls.cs:5` |
| ACTIONS | Pick up | F | `M2Prototype.cs:78` |
| | Ground throw | chuột trái sáng + nhãn HOLD | `M2Prototype.cs:40-41`; giữ để gồng, thả để ném: `Scripts/M2/M2ChargeState.cs:21-35` |
| | Lob throw | chuột phải sáng + nhãn HOLD | như trên |
| | Cancel charge | R | `M2Prototype.cs:62` |
| | Use item | Q / E | `M4bPrototype.cs:65` |
| | Drop item | G + Q / E | `M4bPrototype.cs:51` |
| | Place / cancel glue | chuột trái / chuột phải | `M4bPrototype.cs:70-71` |
| | Match menu | ESC | `Scripts/M6b/M6bMatchUi.cs:220` |

  So với ảnh: bỏ ALT (Dash là C), bỏ chữ LMB/RMB (thay bằng icon chuột), bỏ câu "Hold mouse to charge. Release to throw." (thay bằng nhãn HOLD), thêm dòng đặt/hủy keo.
- **Reconnecting**: icon wifi xanh có "!" cam (`M6bWifi`), RECONNECTING (hoặc WAITING FOR OPPONENT khi đối thủ mất kết nối), The match is paused., ô navy số giây cyan + TIME REMAINING, thanh tiến trình cyan viền navy (15 s, `M0cRecoveryRules.ReconnectSeconds`), nút CANCEL & LEAVE viền navy, dòng đỏ "Leaving forfeits the match.".
- **Connection lost**: wifi cam có "x", CONNECTION LOST, "Reconnect time expired." / "Return to Play to create or join a room." (lần 013; bỏ "No confirmed match result is available."), nút xanh BACK TO PLAY có tam giác cam (về màn Play như trước).
- **Connection restored**: wifi xanh lá có dấu tích, Get ready to continue., vòng tròn navy số cyan (3 s, `ResumeSeconds`), MATCH RESUMES IN, 3 chấm (chấm thứ n sáng sau mỗi 1/3 thời gian).
- **Get Ready**: GET READY chữ navy 96 px (không pill), Round N, vòng tròn navy số cyan, ROUND STARTS IN, 3 chấm. Khi chưa đồng bộ vẫn là SYNCHRONIZING COURT / Please wait (tiêu đề dài tự nhỏ lại, không xuống dòng).
- Sửa kèm: các nút overlay có `min-width: 300px`. Trước đây CANCEL & LEAVE, BACK TO PLAY, RETRY CLEANUP bị co về rộng 0 (Button có phần tử con nên tự đo bằng 0).
- Ảnh: `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/012_2026-11-17_controls-ketnoi-getready`.
- **Tín hiệu trên sân khớp pill bóng (lần sửa 016)**: khi pill hiện `PICKUP` (cửa sổ nhặt của `Loop.ReceiverSlot`), vòng dưới bóng có cùng màu bên (xanh #1E6FE0 / cam #F26A1B) và dải đếm giờ cùng số giây còn lại; bóng nằm sàn không có cửa sổ thì vòng ngà. Chi tiết: [graphics.md](graphics.md).
- **Lần sửa 013** (2026-11-17), chỉ hình ảnh và câu chữ: keycap Controls to ~1,3 lần (cao 50 → 64 px, chữ 26 → 34 px), dòng 62 → 68 px, trang Controls đẩy lên 18 px để 8 dòng ACTIONS không chạm dải đáy. Icon chuột cao bằng keycap; cả nửa trên của nút được dùng tô cyan, nút kia navy (Ground throw = trái, Lob throw = phải); nhãn HOLD nằm cạnh phải chuột; icon Aim cân hai mũi tên. Công cụ chụp kiểm thêm "thẻ không chạm dải đáy". Ảnh: `.../Previews/Current/013_2026-11-17_controls-lost-chinh`.

## Kiểu nút thống nhất — lần sửa 017 (2026-11-18)

`Scripts/M6b/M6bButtonSkin.cs`, gắn vào gốc UI của menu chính (`M6aFrontend`) và của trận (`M6bMatchUi`); mọi nút chữ bên trong (kể cả Settings, Controls, hộp KEEP THESE SETTINGS, modal) được vẽ bằng style inline nên thắng USS cũ của từng màn; hình dạng (kích thước, bo góc, cỡ chữ) giữ như màn định nghĩa. Không đổi logic nút, dữ liệu mạng; protocol 5. [code]

| Trạng thái | Nền | Viền | Chữ |
|---|---|---|---|
| Thường | kem #FFF8EC | navy #16264A, 5 px | navy |
| Sáng (nút thường) | xanh #0A94E3 | navy | trắng |
| Sáng (nút nguy hiểm) | đỏ #D6391A | navy | trắng |
| Vô hiệu | kem nhạt #F6F1E8 | xám #A3A9B5 | xám |

- Chuyển màu 0,1 s. Không còn mũi tên chọn (`sel-arrow` trong trận, `.triangle` ở menu chính) và không còn nút chữ trơn hay nút có màu sẵn; ảnh nền nút (PLAY, CREATE/JOIN, READY) bị tắt.
- **Chỉ một nguồn làm sáng**: chuột (nút dưới con trỏ, sau khi chuột di chuyển) hoặc bàn phím (nút đang focus, sau khi bấm mũi tên/Tab). Mở màn mới (`M6bButtonSkin.Reset`: đổi màn trận, `Show`/`OpenModal`/`CloseModal` của menu chính, mở Settings/Controls, hộp KEEP) thì chưa nút nào sáng. Enter/Space vẫn bấm nút đang focus.
- **Nút nguy hiểm** (theo chữ trên nút): chứa LEAVE, FORFEIT hoặc QUIT, tức FORFEIT & LEAVE, LEAVE MATCH, CANCEL & LEAVE, LEAVE ROOM (lobby, kết quả trận, hộp xác nhận), QUIT (menu chính, hộp xác nhận).
- Không áp dụng: nút icon (cài đặt, thông tin, chép mã phòng), bánh răng HUD, mục trong danh sách dropdown (giữ tô xanh nhạt khi hover), thẻ lựa chọn và nút tab / nam-nữ / xoay của màn Character; slider, toggle, dropdown giữ nguyên.
- Màn kết quả: dòng nhỏ dưới thanh điểm luôn là FINAL SCORE; lý do kết thúc không vẽ đè lên số: hết giờ kết nối lại thì không có câu lý do, bỏ cuộc / cả hai mất kết nối thì hiện ở dòng trên ô điểm ("Match ended by forfeit." / "Both players disconnected.").
- Kiểm tra: SettingsCheck (menu chính và Settings: mở không sáng, hover xanh/đỏ, phím ↓ chuyển focus, nút vô hiệu), dòng `BUTTONS` của OverlayCapture (mỗi màn: nút sáng nào, chữ lý do có đè lên điểm không). Ảnh: `Previews/Current/017_2026-11-18_kieu-nut`.

## Đồng bộ hộp thoại và menu — lần sửa 018 (2026-11-18)

Chỉ UI; không đổi logic nút, dữ liệu mạng; protocol 5. [code]

- **Menu chính** (PLAY / CHARACTER / QUIT, lớp `main-item`): khi chưa chọn chỉ là chữ navy, không ô, không viền (`M6bButtonSkin`: nền và viền trong suốt). Khi rê chuột hoặc focus sau khi điều hướng phím: ô xanh #0A94E3, viền navy, chữ trắng (QUIT cũng xanh ở đây). Mở màn không mục nào sáng; không tam giác cam.
- **Hộp Quit và Leave Room** (modal của menu chính, class `confirm` trên `modal-card`): mẫu của Leave Match: thẻ kem viền navy 6 px bo 44, icon (Quit: `M6bPower` nguồn; Leave Room: `M6bWarning`), tiêu đề Baloo 2 64 px, một dòng mô tả 36 px, hàng nút CANCEL | QUIT / LEAVE (360×80, chữ 38). Quit: tiêu đề "Close Dodge & Dislodge?", không dòng mô tả. Leave Room: "LEAVE ROOM?" / "Leaving closes this waiting room." (bỏ câu về khách; logic rời phòng của khách không đổi). Không có dòng gợi ý ESC; ESC vẫn hủy hộp. Các loại hộp khác (HOW TO PLAY, lưu nhân vật) giữ bố cục dọc cũ.
- **Nút LEAVE ROOM ở phòng chờ**: rộng 328 px, cao 66, đệm trái 78 (tam giác cảnh báo 40×42 ở 22 px) / phải 22, chữ 30 px; nằm gọn trong viền navy ở 1080p và 720p; hover đỏ.
- **Menu trong trận (ESC), phương án B**: bỏ "MATCH MENU" và "The match is still live."; pill "MENU" (navy #16264A, chữ trắng 62 px, cao 92) chính giữa, đè lên mép trên thẻ (viền 6 px); mỗi bên 2 tia cam #F26A1B bo tròn 38×9 xòe ±24°. Ba nút cùng rộng 480×90, nội dung canh trái: ô icon 58×58 bo 16 (KEEP PLAYING xanh #0A94E3 ▶; SETTINGS vàng cam #F2A11B bánh răng; LEAVE MATCH đỏ #D6391A cửa ra + mũi tên; vẽ vector `M6bMenuGlyph`) + chữ. Hover: xanh / đỏ (LEAVE MATCH), chữ trắng; ô icon trùng màu nền khi sáng (xanh trên xanh, đỏ trên đỏ) có viền trắng 3 px (`.dd-lit > .btn-icon`). Gợi ý "ESC Resume" giữ nguyên.
- Ảnh: `Previews/Current/018_2026-11-18_dong-bo-hop-thoai-menu`.

## Màn Character: sửa lỗi bóng chân, idle tại chỗ và hàng dưới — lần sửa 019 (2026-11-20)

Chỉ UI, hình ảnh và animation local; không đổi dữ liệu mạng; protocol 5. Tham chiếu: `F:/Dodge&Dislodge/DodgeDislodge_Art/Preferences/RoundAthlete hair customization preview.png` và `RoundAthlete varsity outfit customization.png`. [code]

- **Bóng đổ mềm dưới chân nhân vật xem trước** (`Scripts/M6a/M6aLobbyPreview.cs`, `Resources/ItemPickupMarker.shader`):
  - **Nguyên nhân lỗi cũ**: `M6aLobbyPreview` tạo `shadowMaterial` lúc chạy bằng `Shader.Find("Universal Render Pipeline/Unlit")` và bật keyword `_SURFACE_TYPE_TRANSPARENT`. Trong `URP/Unlit.shader`, `_SURFACE_TYPE_TRANSPARENT` là `#pragma shader_feature_local_fragment`; vì không có `.mat` nào trong scene/Resources dùng `URP/Unlit` ở chế độ Transparent nên khi build Player (`DodgeDislodge.exe`) biến thể này bị strip, khiến `OutputAlpha(..., IsSurfaceTypeTransparent() /* false */)` ép `alpha = 1.0` trên toàn mặt phẳng `shadowQuad`, tạo thành thanh chữ nhật đen đặc dưới chân. Ngoài ra ở góc camera trực giao thấp (~5,14°), mặt phẳng `Soft body shadow` 1,15×0,65 m đặt giữa hai chân với `PreviewContactOpacity = 1.5` tạo dải tối ngang nối giữa hai bàn chân.
  - **Cách sửa**: dùng shader `Resources/ItemPickupMarker` (luôn có trong `Resources/`, `Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha`, `ZWrite Off`, không có `shader_feature` bị strip và không có pass `DepthOnly`/`DepthNormalsOnly`) cùng lưới đĩa tròn 48 đoạn màu đỉnh chuyển mềm ra mép (`MakeShadowDiscMesh`, đổi sang Linear). Hai bóng tiếp xúc dưới lòng bàn chân (`Left/Right foot contact`, 0,54×1,45 m xoay theo `ViewYaw`, `_Fade = 0,72`) và bóng ambient nhẹ dưới thân (`Soft body shadow`, 0,96×1,50 m, `_Fade = 0,22`). Giữ tên material `"Lobby shared soft foot shadow"`. Đạt trên cả Low và High, nam và nữ.
- **Điều khiển xoay** (`M6a/UI/Frontend.uxml`, `Character.uss`, `Scripts/M6a/M6aFrontend.Character.cs`): bỏ hai nút `character-left` (`◀`) và `character-right` (`▶`); giữ nút `RESET VIEW` (`character-reset`, `min-width: 220px`) căn giữa bên dưới nhân vật xem trước, dùng kiểu nút thống nhất lần 017 (`M6bButtonSkin`). Kéo chuột trên `character-preview` để xoay giữ nguyên.
- **Cử động idle tại chỗ** (`Scripts/M6a/M6aLobbyPreview.cs`): bật bộ cử động của Room Lobby (`LobbyIdleSoft`, `LobbyScratchHead`, `LobbyLookAround` trong `Resources/RoomLobbyStyle.asset`, kèm liếc mắt `ExpressionGazeHorizontal`, chớp mắt `ExpressionBlink` và khóa bàn chân hai xương `M6aLobbyKinematics.Solve`) cho `characterScreen` (nhịp nghỉ giữa hai cử động trên màn Character là 2,4–4,0 s; Room Lobby giữ 12–22 s). Khi đổi tóc/outfit/phụ kiện hoặc đổi `MALE`/`FEMALE` giữa chừng trên cùng slot `"character-preview"`, `SetPlayer` bảo toàn `Clock`, `IdlePhase`, `Gesture`, `GestureAge` và đánh giá ngay `AdvanceMotion(s, 0)` sau khi lấy mốc bàn chân rest-pose để không bị khựng hay reset animation.
- **Bảng CUSTOMIZE** (`M6a/UI/Character.uss`, `Scripts/M6a/M6aFrontend.Character.cs`): ẩn và xóa chữ của `character-feedback` (bỏ `"Saved look · Drag to rotate"`, `"Preview · APPLY to save"`, `"LOOK SAVED"`). Giữ nguyên bố cục và các ô lựa chọn trong bảng; giảm đệm ngang `.character-tabs Button` (`padding: 0 4px`) để chữ `"ACCESSORIES"` nằm gọn trên một dòng ở cả 1080p và 720p.
- **Hàng dưới cùng** (`M6a/UI/Character.uss`, `Scripts/M6b/M6bButtonSkin.cs`, `Resources/CharacterUI/Portrait_Female.png`):
  - Công tắc `MALE` / `FEMALE` (`.character-sex`): viền navy `#16264A` kín đủ 4 phía (`border-width: 4px`, đáy `5px`, `padding: 4px`, `overflow: hidden`); hai nút con `margin: 0; flex: 1 1 0; width: 50%` chia đúng hai nửa bằng nhau, không đè lên viền phải ở cả 1080p và 720p.
  - Chân dung `Portrait_Female.png`: render 3D mới từ model nữ (`style.Female`, tóc mặc định `hair.default.female`) theo quy trình chân dung HUD (ánh sáng preview Character, nền magenta `#FF00FF` tách nền + khử viền tím), ẩn màu băng đô cam (gán vật liệu tóc nâu cho submesh băng đô trong bản chụp chân dung) và xoay nhẹ phần đuôi tóc + dây buộc cam sang bên phải như ảnh tham chiếu.
  - Nút `APPLY` (`character-apply` trong `M6bButtonSkin.IsLit`): khi chưa có thay đổi (`!enabledInHierarchy`) ở trạng thái vô hiệu xám (`state = 3`); ngay khi có thay đổi (`enabledInHierarchy`) hiện kiểu nút chính xanh `#0A94E3`, viền navy 5 px, chữ trắng (`state = 1`).
- **Ảnh và bằng chứng**: `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/019_2026-11-20_character-sua-loi-idle` (`SO-SANH_overlay-char-hair`, `SO-SANH_overlay-char-outfit` có cột `THAM CHIẾU`; `SO-SANH_overlay-char-accessories`, `SO-SANH_overlay-char-female`, `SO-SANH_overlay-char-apply`, `SO-SANH_overlay-char-low`, `SO-SANH_overlay-char-female-low`, các bản `-720p`, và dãy 8 khung cử động `sau_overlay-char-idle.png` + `sau_overlay-char-idle-{male,female}-1..4.png`).
