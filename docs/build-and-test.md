# Build, chạy hai peer và bộ kiểm tra

Đường dẫn tính từ `Dodge&Dislodge/` (thư mục project Unity) trừ khi ghi khác. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.
Quy tắc bắt buộc (không batchmode khi Editor đang mở, chạy trên repo chính, GUID/.meta, protocol): [../CLAUDE.md](../CLAUDE.md#quy-tắc-unity).

## Yêu cầu môi trường

- Unity **6000.6.5f1** (`ProjectSettings/ProjectVersion.txt`). Đường dẫn `Unity.exe`: xem dòng "Unity.exe trên máy chính" trong [../CLAUDE.md](../CLAUDE.md), mục "Lệnh thường dùng". Đường dẫn đó **chỉ đúng cho máy chính**; trên máy khác, hỏi người dùng. [code: ProjectVersion; máy chính: kiểm tra 2026-11-14]
- Python 3 (có sẵn) cho script kiểm tra tĩnh. Blender và ffmpeg **không có trên PATH**: dùng đường dẫn người dùng cung cấp.

## Mở, đóng và refresh Editor

Agent được tự mở/đóng Editor (quy tắc 2026-11-17, cập nhật 2026-11-19: người dùng không sửa Unity khi AI làm việc), qua các cách dưới đây. **Vẫn cấm:** gửi phím/chuột, đưa cửa sổ lên trước hay thao tác cửa sổ trên máy người dùng. [code]

| Lệnh (từ thư mục repo) | Làm gì | Kết quả |
|---|---|---|
| `powershell -File "Dodge&Dislodge/scripts/Editor-Control.ps1" -Action Status` | Liệt kê tiến trình Editor của project (bỏ qua AssetImportWorker, batchmode) và lockfile | — |
| `... -Action Open` | Từ chối nếu project đã mở hoặc lockfile đang bị giữ. Chạy `Unity.exe -projectPath` (cửa sổ thu nhỏ), gửi `Temp/EditorRefresh.request` lặp lại đến khi được trả lời = Editor đã biên dịch xong, sẵn sàng nhận request. Hết giờ (mặc định 600 s) → xem `Logs/Editor.log` (license, Safe Mode, lỗi biên dịch) | `READY after N s` |
| `... -Action Refresh` | `AssetDatabase.Refresh` trong Editor đang mở. Nếu kéo theo biên dịch, gửi lại một request: request chỉ được xử lý khi không còn biên dịch/import, nên câu trả lời thứ hai nghĩa là code mới đã nạp | `Logs/EditorRefresh.result` |
| `... -Action Quit` | Đóng an toàn: ghi `Temp/QuitEditor.request`. `Assets/Editor/EditorQuitTools.cs` kiểm tra Play Mode, scene `isDirty`, prefab stage chưa lưu, asset trong `Assets/` hoặc `ProjectSettings/` mang cờ dirty (so JSON với đĩa, bỏ qua `Font Texture`). Còn lý do → `REFUSED`, script trả mã 2. Sạch → `QUITTING`, `EditorApplication.Exit(0)`; script chờ tiến trình thoát và `Temp/UnityLockfile` biến mất | `Logs/QuitEditor.result` |
| `... -Action ForceQuit` | Đóng có dự phòng kill (quyết định 2026-11-19): (1) thử `QuitEditor` trước (mặc định chờ 60 s, `-QuitTimeoutSeconds`); (2) nếu bị từ chối hoặc hết 60 s, kiểm tra `Logs/Editor.log` và chờ đến khi Unity không đang biên dịch/import asset (`-IdleWaitSeconds`, mặc định 120 s; quá hạn thì dừng, không kill); (3) chạy `Stop-Process -Force` và chờ tiến trình thoát; (4) xóa `Temp/UnityLockfile` nếu còn. In log rõ từng bước kèm thời điểm và lý do để ghi vào báo cáo | log stdout (`CLOSED cleanly` / `FORCE-CLOSED`) |

- Kết quả ghi vào `Logs/` vì Unity xóa `Temp/` khi thoát bình thường. Request cũ hơn tiến trình Editor (sót lại sau crash) bị bỏ qua, ghi `IGNORED stale`. Trong batchmode công cụ không làm gì.
- Log Editor của Unity 6.6 nằm ở **`Dodge&Dislodge/Logs/Editor.log`**; `%LOCALAPPDATA%\Unity\Editor\Editor.log` chỉ còn vài dòng đầu.
- Đo 2026-11-17 (máy chính): đóng ~4 s (trả lời 0,3–0,4 s, tiến trình thoát và lockfile biến mất 3,8–4,2 s); mở đến sẵn sàng 20,6 s (Library đã có, không reimport).

## Build Windows

Chỉ build khi người dùng yêu cầu. Cả hai đường đều build **một scene** `Assets/Scenes/M6bFrontend.unity`, Windows x64 **Development**. [code]

### A. Build hiện hành, không Prepare — dùng cái này

`Editor/M6bCurrentBuildTools.cs` `Build()` / `BuildTo()`:
1. Chạy `M1CrouchRegressionChecks.Run` và `M6bProjectTools.Validate` (chỉ đọc).
2. Build vào `Builds/M6bWindows_<UTC yyyyMMdd_HHmmss>` hoặc thư mục trong `-dd-build-output` (phải nằm trong `Builds/`). **Từ chối nếu thư mục đã tồn tại**, nên không ghi đè build cũ.
3. Ghi `M6b-build.txt`: UTC, Unity, BuildGUID, scene, SHA256 của `M0dBallRules.cs`, `Assembly-CSharp.dll`, `M1MovementSnapshot.cs`, `M1CrouchState.cs`, `M1AppearanceStore.cs`, `HairCosmeticCatalog.asset`, `AccessoryCatalog.asset`, `Frontend.uxml`; dòng schema/protocol; `SessionFlowRevision` (từ `Assets/Resources/SessionFlowRevision.txt`, đóng dấu bởi `Editor/SessionFlowTrialTools.cs`).

Ba cách gọi:
- Menu `Dodge & Dislodge/M6b/Build current saved scene (new folder)`.
- Editor đang mở: ghi đường dẫn đích vào `Temp/M6bCurrentBuild.request`; kết quả ở `Temp/M6bCurrentBuild.result` (`BUILDING` / `PASS` / `FAIL`).
- Editor đóng:
  ```powershell
  & "F:\Unity\6000.6.5f1\Editor\Unity.exe" -batchmode -quit -projectPath "F:/Dodge&Dislodge/dodge-and-dislodge/Dodge&Dislodge" `
    -executeMethod DodgeDislodge.Editor.M6bCurrentBuildTools.Build `
    -dd-build-output "Builds/M6bWindows_20261114_<Tên>_v001" -logFile "Logs/M6b/<Tên>-build.log"
  ```

Quy ước tên: `M6bWindows_<yyyyMMdd>_<Tính năng>_v<NNN>`. Sau build, ghi thư mục, protocol, revision vào [CURRENT.md](CURRENT.md#build-mới-nhất).

### B. `M6bProjectTools.BuildVerified` — tránh dùng

Dùng bởi `scripts/Build-M6bWindows.ps1 -UnityPath <exe>`. Gọi `RunChecks()` → **`Prepare()` ghi lại scene** (protocol = `M6bProjectTools.ProtocolVersion`, MatchTree, Build Settings), rồi build vào thư mục cố định `Builds/M6bWindows/` (**ghi đè** mỗi lần) và nén zip. Manifest chỉ có SHA256 của exe. [code]

## Chạy và test hai peer

- **Kiến trúc:** phòng private 2 người, Distributed Authority qua Multiplayer Services; người tạo nhận mã phòng, người kia vào bằng mã. Xem [networking.md](networking.md). [code]
- **Cùng máy (cách đã dùng):** Unity Editor (Play `M6bFrontend`) tạo phòng; chạy `DodgeDislodge.exe` trong thư mục build, chọn Play → nhập mã. Editor và Player tự dùng hai profile đăng nhập khác nhau (`m0a_editor` / `m0a_windows`). Hai Player trên cùng máy: thêm `-dd-profile <tên>` khác nhau. [code: profile; docs: quy trình]
- **Hai máy:** chép **toàn bộ** thư mục build (exe, `DodgeDislodge_Data`, `MonoBleedingEdge`, các DLL) sang máy kia. Hai bên phải dùng **cùng build** (cùng protocol, cùng `SessionFlowRevision`) và tạo phòng mới. **Chưa từng thực hiện cho build M6b hiện hành.** [docs]
- **Cờ thường dùng** (đọc qua `M0aLocalSettings.Argument`): `-dd-character male|female`, `-dd-profile <tên>`, `-dd-quality low|high`, `-dd-graphics-look refined|previous`, `-dd-expression off`, `-dd-male-look toy`, `-dd-rig-debug 1`. Có khoảng 50 cờ `-dd-*`; kiểm tra parser trước khi dùng cờ khác. [code]
- **Ghi bằng chứng đúng loại** (xem CLAUDE.md): smoke headless "Frontend ready" chỉ chứng minh khởi động; `Curl error 35` hay gặp trong smoke và chưa được giải thích. Log build/smoke cũ ở `Logs/M6b/`. [docs]

## Bộ kiểm tra

Namespace `DodgeDislodge.Editor`. "Ghi?" = có sửa/lưu asset hoặc scene. [code]

| Kiểm tra | Cách chạy | Ghi? | Chạy ngay? |
|---|---|---|---|
| `scripts/Validate-M6bSource.py` — liên kết UXML/USS/asset, GUID; **protocol**: scene `M6bFrontend` và mọi literal C# = `M6bProjectTools.ProtocolVersion`; không compile | `python scripts/Validate-M6bSource.py` | Không | **Có** |
| `scripts/Test-JoinABSource.py` — hợp đồng source join/rejoin | `python scripts/Test-JoinABSource.py` | Không | **Có** |
| `scripts/Test-M6aRelayCapture.ps1` — unit test script capture | `powershell -File scripts/Test-M6aRelayCapture.ps1` | Không | **Có** |
| `M1CrouchRegressionChecks.Run` | `-batchmode -quit -executeMethod DodgeDislodge.Editor.M1CrouchRegressionChecks.Run` | Không | Có, khi có Unity và Editor đóng |
| `M6bProjectTools.Validate` | menu `M6b/Validate assets` hoặc `-executeMethod …M6bProjectTools.Validate` | Không | Như trên |
| `SessionFlowProductionTools.Run` — 27 kiểm tra clock/outfit/hair/accessory/font/thời lượng | `-executeMethod …SessionFlowProductionTools.Run` hoặc file `Temp/SessionFlowPrepare.request` | **Có** (đặt protocol = hằng số chung, lưu scene) | Có, chấp nhận việc ghi scene |
| `M6bProjectTools.RunChecks` — M6a/M4 + M1/M2 regression + presentation | menu `M6b/Run offline checks` | **Có** (gọi `Prepare()`) | Tránh chạy khi không được yêu cầu |
| Kiểm tra Play Mode (~35 file: `*NativeChecks`, `MainMenuChecks`, `RoomLobbyChecks`, `CharacterOutfitChecks`, `CharacterAccessoryChecks`, `M0aOfflinePlayCheck`…) | menu trong Editor đang mở; không chạy với `-quit` | Tùy file; nhiều cái tạo fixture | Cần Editor (chạy trên repo chính) |
| `AccessoryGameplay` riêng (`Editor/CharacterAccessoryGameplayOnly.cs`) — phụ kiện owner/remote, ragdoll; host + client NGO loopback một tiến trình | Editor đang mở scene `M6bFrontend` đã lưu: tạo `Temp/AccessoryGameplayOnly.request`; kết quả `Temp/AccessoryGameplayOnly.result` | Không (chỉ ghi `Temp/`; khôi phục PlayerPrefs appearance) | Cần Editor |
| **`VisualCapture`** (`Editor/VisualCaptureTools.cs`) — ảnh camera gameplay: mặc định 3 ảnh High (`1start`, `3highflight`, `5items`); chọn được trạng thái và mức; 1920×1080; thêm chữ `hud` vào request để ghép HUD production (2026-11-17) | Editor đang mở scene `M6bFrontend` đã lưu: ghi `Temp/VisualCapture.request` với `<thư mục lần sửa> <truoc/sau/A..D/nhap_ten> [low/high/both] [all hoặc danh sách trạng thái] [hud]`; kết quả `Temp/VisualCapture.result` | Không ghi asset/scene; ghi PNG mới vào thư mục lần sửa, tự ghép `SO-SANH`; khôi phục PlayerPrefs và Low/High | Cần Editor |
| **`PortraitBase`** (`Editor/PortraitBaseTools.cs`) — 1 ảnh base chân dung HUD cho mỗi kiểu tóc của mỗi giới (hiện 12), 1024×1024 nền magenta | Editor đang mở scene `M6bFrontend` đã lưu: tạo `Temp/PortraitBase.request`; kết quả `Temp/PortraitBase.result` | Không ghi asset/scene; ghi PNG vào `DodgeDislodge_Art/Portraits/base/` (ngoài repo), không ghi đè ảnh đã có. Nhập vào game: `python tools/art/import_portraits.py` ([art-pipeline.md](art-pipeline.md#chân-dung-hud)) | Cần Editor |
| **`OverlayCapture`** (`Editor/OverlayCaptureTools.cs`) — ảnh 1920×1080 các overlay: `menu`, `leave`, `settings`, `round-won`, `victory`, `defeat` (trong trận, ghép lên camera gameplay) và `settings-main` (menu chính); `get-ready`, `reconnecting`, `lost`, `restored`, `controls` (trong trận; màn recovery dựng từ bản sao recovery snapshot, không ngắt mạng thật; get-ready trỏ UI vào match/recovery thật của fixture), `controls-main` (menu chính); thêm `<shot>-720p` cho các màn kết quả, Settings, Controls, kết nối, Get Ready (chỉ panel UI ở 1280×720 trên nền xám). Mỗi shot ghi dòng `LAYOUT` vào kết quả: chữ không vừa một dòng, thẻ/dải ra ngoài màn hình | Editor đang mở scene `M6bFrontend` đã lưu: `Temp/OverlayCapture.request` = `<thư mục lần sửa> <nhãn> [all hoặc danh sách]`; kết quả `Temp/OverlayCapture.result`. Ảnh `<nhãn>_overlay-<màn>.png`; thêm `thamchieu_<góc>.png` (bản chép ảnh tham chiếu) thì SO-SANH có 3 cột | Overlay production được điều khiển từ **bản sao snapshot** (đặt sẵn kết quả round/trận, không chơi thật tới kết thúc); PLAY AGAIN được bật cho ảnh như trận thật. Không ghi asset; panel menu chính chụp qua bản sao PanelSettings | Cần Editor |
| **`SettingsCheck`** (`Editor/SettingsChecks.cs`) — đổi từng mục Settings, kiểm tra hiệu lực + PlayerPrefs, hỏi KEEP tự quay về sau 10 s thật, KEEP lưu, khởi động lại (phiên Play Mode mới) giữ giá trị, Settings trong trận cùng giá trị, RESET | Editor đang mở scene đã lưu: `Temp/SettingsCheck.request`; kết quả `Temp/SettingsCheck.result` | Sao lưu và khôi phục mọi khóa PlayerPrefs đã đụng. Trong Editor cửa sổ không đổi kích thước thật (cần exe) | Cần Editor |
| **`CharacterCapture`** (`Editor/CharacterCaptureTools.cs`) — ảnh preview màn Character: `nam-truoc`, `nam-34`, `nam-dau`, `nu-truoc`, `nu-34`, `nu-dau`, `bangdo-sau`, `bangdo-34`, `phukien-tainghe` (nam đeo Headphones, 3/4), `outfit-hoodie` (nữ mặc Coral Hoodie) | Như trên với `Temp/CharacterCapture.request`: `<thư mục lần sửa> <truoc/sau/A..D/nhap_ten> [all/band/shots=a,b] [low/high] [msaa]`; kết quả `Temp/CharacterCapture.result` | Không ghi asset/scene; chỉ đổi bản nháp chưa lưu của màn Character; ghi PNG mới, tự ghép `SO-SANH` | Cần Editor |
| **`CosmeticQualityCheck`** (`Editor/CosmeticQualityChecks.cs`) — model dựng với Silver Helix + Coral Hoodie, chủ đổi sang Headphones + Navy Tracksuit, đổi Low/High qua lại; vật liệu phụ kiện và áo trên model chủ và bản sao client phải đúng món mới (8 kiểm tra) | Editor đang mở scene `M6bFrontend` đã lưu: tạo `Temp/CosmeticQualityCheck.request`; kết quả `Temp/CosmeticQualityCheck.result` | Không ghi asset/scene; khôi phục PlayerPrefs và Low/High | Cần Editor |
| Menu "Current Main Menu" / "Current Character UI" | `Editor/MainMenuLiveCheck.cs`, `Editor/CharacterLiveChecks.cs` | Không (Play Mode) | Cần Editor |
| `scripts/Capture-M6aRelayTrace.ps1`, `Collect-M4cNetworkLogs.ps1` | cần exe hoặc Editor.log | Không | Khi có log |
| `tools/testing/Invoke-SessionFlowInput.ps1` | cần PID của Player và Editor đang chạy | Không | Khi đang test |
| `tools/testing/make_comparison.py` — ghép `truoc_`/`sau_` (hoặc `A_`…`D_`) cùng góc thành `SO-SANH_<goc>.png` có nhãn; nhãn tùy chọn trong `NHAN.txt` | `python tools/testing/make_comparison.py "<thư mục lần sửa>"` (Python + Pillow có sẵn trên máy chính) | Chỉ ghi lại các file `SO-SANH_*` | **Có** |
| `tools/testing/summarize_session_flow.py`, `assemble_session_flow_video.py` | Python; video cần ffmpeg | Không | Một phần |

Không có test Unity Test Framework: gói `com.unity.test-framework` có trong manifest nhưng không có asmdef/thư mục Tests. [code]
Có 58 menu `Dodge & Dislodge/...`, phần lớn là Open/Validate/Prepare/Build của các mốc cũ M0a–M4c. **Không bấm Prepare hay Build của mốc cũ.**

## Bản sao project `F:\DD_hudcheck_copy` — ĐÃ NGỪNG DÙNG (2026-11-19)

Quyết định người dùng ngày 2026-11-19: **bỏ việc dùng bản sao `F:\DD_hudcheck_copy`**. Mọi ảnh, test, Play Mode scripted và build chạy trực tiếp trên **repo chính** (`Dodge&Dislodge/`), vì người dùng không sửa Unity khi AI đang làm việc và AI được đóng/mở Editor bằng `Editor-Control.ps1`. Thư mục `F:\DD_hudcheck_copy` đã ngừng dùng — **không xóa**, để người dùng tự xóa.

## Ảnh và video trước/sau cho thay đổi hình ảnh

Bắt buộc sau mỗi lần sửa đáng kể về hình ảnh: màu, ánh sáng, vật liệu, model, UI, bối cảnh, hiệu ứng. Sửa logic mà không đổi hình ảnh thì không cần. [quy tắc người dùng 2026-11-15]

- **Nơi lưu:** `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current` (ngoài repo). Mỗi lần sửa hình ảnh (mỗi lượt có commit) là **một thư mục** `<NNN>_<YYYY-MM-DD>_<mo-ta-khong-dau>`, số ba chữ số tăng dần theo thời gian, không có thư mục con. Ngoại lệ đã được cho phép của quy tắc "xin phép trước khi ghi vào thư mục art": trong `Previews/Current` được thêm, di chuyển, đổi tên; **không xóa và không ghi đè**. [quy tắc người dùng 2026-11-15]
- **Cặp TRƯỚC/SAU:** cùng góc camera, cùng độ phân giải, cùng thời điểm hoặc trạng thái trong trận, cùng mức Low/High, cùng nhân vật và trang phục. Ảnh TRƯỚC phải chụp **trước khi sửa** (hoặc từ commit/build trước đó).
- **Số ảnh:** mặc định 3 ảnh mức High: `1start` (xuất phát), `3highflight` (bóng HIGH đang bay), `5items` (vật phẩm). Chỉ chụp thêm khi thay đổi thực sự cần, tối đa 5 trạng thái: đụng nhân vật thì thêm `4ragdoll` hoặc `2holdrun`; đổi riêng cho Low thì thêm Low. Ảnh trước và sau phải cùng bộ trạng thái và mức. [quy tắc người dùng 2026-11-15]
- **Tên file trong thư mục lần sửa:** `truoc_<goc>.png`, `sau_<goc>.png` (ảnh gốc); `nhap_<n>_<goc>.png` (bản thử bị bỏ); `A_<goc>.png`…`D_<goc>.png` (so sánh nhiều phương án); `SO-SANH_<goc>.png` (ảnh ghép cạnh nhau có nhãn chữ, **thứ người dùng xem**); `GHI-CHU.txt` (3–6 dòng tiếng Việt: đổi gì, thông số chính, commit nào, quay về thế nào; ảnh nào thiếu thì ghi ở đây, không chụp lại); `NHAN.txt` (tùy chọn, nhãn cho ảnh ghép). Góc: `tran-<trạng thái>` (mức High), `tran-low-<trạng thái>`, và các góc preview `nam-*`, `nu-*`, `bangdo-*`. Nếu ảnh trước của một lần sửa chính là ảnh sau của lần trước thì chép bản sao. Video `.mp4` theo cùng quy ước.
- **Thư mục khác trong `Previews/Current`:** `F12/` (ảnh phím F12), `_cu/` (ảnh và clip không thuộc lần sửa nào, kể cả các clip theo mốc cũ; `_cu/DA-CHUYEN.txt` ghi lại đợt sắp xếp 2026-11-15). Thư mục `Gameplay/` cũ để trống: hai build `LookV003_v001` và `ArenaColor_v001` vẫn ghi ảnh F12 vào đó.
- **Cách chụp:** từ bên trong Unity (Play Mode có script, `ScreenCapture`, render request, Recorder nếu sau này cài) hoặc nhờ người dùng chụp từ exe. **Không điều khiển phím, chuột hay cửa sổ trên máy người dùng.**
- **Báo cáo cuối việc** chỉ đưa đường dẫn thư mục lần sửa và các file `SO-SANH_*.png`, kèm: chụp trong Editor Play Mode hay exe build; độ phân giải; có post-processing hay không. Ảnh chụp trong Editor có thể khác exe (render request ngoài màn hình, Game view, Development build), nên luôn ghi rõ nguồn.
- **Công cụ hiện có** (2026-11-15) [code]: gói Unity Recorder **không có** trong `Packages/manifest.json`; module `screencapture` có sẵn. ffmpeg không có trên PATH và không còn trong `_art_staging`; các script `tools/art/encode_*.py`, `tools/testing/assemble_session_flow_video.py` cần đường dẫn ffmpeg do người dùng cung cấp. Lớp chụp runtime có sẵn: `Scripts/M1/M1GameplayTrialCapture.cs` (camera gameplay thật, ghép lớp HUD, PNG/JPG, 24 khung/giây), `Scripts/M6b/SessionFlowCapture.cs`, `Scripts/M6a/RoomLobbyRecorder.cs`; phần lớn luồng `Temp/*.request` đang chụp ảnh đều gọi `Prepare` hoặc ghi asset, nên không dùng lại nguyên trạng.
- **`Temp/VisualCapture.request`** [code]: ảnh render ngoài màn hình của camera gameplay thật trong Editor Play Mode, góc nhìn host của fixture loopback một tiến trình; nhân vật cố định (trái: nam, `hair.soft_mullet.brown.v1`, `outfit.navy_tracksuit.male.v1`, `accessory.headphones.v1`; phải: nữ, `hair.double_bubble_braids.brown.v1`, `outfit.coral_hoodie.female.v1`, `accessory.gold_chain.v1`). Request: `<thư mục lần sửa> <truoc|sau|A..D|nhap_ten> [low|high|both] [all|1start,2holdrun,3highflight,4ragdoll,5items]`; bỏ trống hai phần cuối thì là `high` và `1start,3highflight,5items`. File `<nhãn>_tran-<trạng thái>.png`; tên đã tồn tại thì bỏ qua và báo trong `.result` (muốn chụp lại: đổi ảnh cũ thành `nhap_<n>_…` trước). Tool tự `AssetDatabase.Refresh()` trước khi vào Play Mode và gọi `make_comparison.py` sau khi chụp. `.result` ghi trạng thái bị bỏ kèm lý do và phép đo post-processing. Vật phẩm được đặt bằng luật spawn thật vào snapshot, nhưng bộ sinh/nhặt theo thời gian không chạy trong fixture. Ảnh phụ thuộc phụ kiện đang lưu trong Editor (lỗi `M1ToyLookBinding`, xem CURRENT.md). **Không phải exe, không có HUD.**
- **`hud` trong VisualCapture** [code, 2026-11-17]: HUD production (`M6bMatchUi`, Update/LateUpdate thật, snapshot thật của host) được dời sang một bản sao PanelSettings render vào RenderTexture 1920×1080 (cùng đường `GymSourceHud` của bộ HUD), rồi ghép (premultiplied) lên ảnh camera. Tên file `<nhãn>_hud-<trạng thái>.png`. Vẫn là Editor Play Mode, không phải exe.
- **Trạng thái bóng trong VisualCapture** [code, 2026-11-18, khảo sát 014]: `b1floor` `b1edge` `b1far` (bóng tự do nằm sàn: giữa sân / góc viền đỏ / phía xa), `b2held`, `b3charge` (gồng thật qua `M2ChargeState`, có đường ngắm), `b4low`, `b5high`, `b6highfall` (HIGH rơi sau lần chạm tường đầu), `b7dead` (Free sau khi chạm sàn, không gây sát thương, còn lăn), `b8fire`, `b9pickup` (bóng đứng yên, cửa sổ PICKUP chạy). Các cú ném là thật; `b1*` đặt bóng bằng snapshot fixture; `b8fire` bật `FireActive` trên snapshot fixture sau cú HIGH thật vì fixture không có `M4bState` để cấp găng. Mỗi ảnh ghi `BALLPX <state> x y r` (pixel ảnh 1920×1080) và `5items` ghi `ITEMPX` để đo tương phản. Thêm (lần sửa 015): `b1line` (bóng nằm trên cung vạch đỏ, điểm sàn dưới pixel 1312,700); phase `A`/`B`/`C` gán vật liệu `Art/Props/DodgeballVariants_v001/DD_Dodgeball_Variant<X>.mat` cho bóng trong lượt chụp (không ghi asset); `LANDPX` (vòng điểm rơi) và `LANDCHECK` (điểm dự đoán so với điểm chạm sàn thật của authority, sau `b6highfall`). `b6highfall` chỉ chạy kèm `b5high`. Lần sửa 016: dòng `RING <state>` (vòng chờ nhặt: hiện/ẩn, đội, tỉ lệ còn lại, bóng có bị làm nhạt, cửa sổ PICKUP của snapshot); `b7dead` chờ thêm 0,08 s để M0dArena kịp vẽ trạng thái Free.
- **`Temp/CharacterCapture.request`** [code]: chụp preview của màn Character (đèn, camera và chuỗi vật liệu riêng của preview) ở 1920×1080 trên nền phẳng; nhân vật dùng tóc và outfit mặc định, không phụ kiện; hai ảnh cận băng đô dùng nam tóc Curls. Request: `<thư mục lần sửa> <truoc|sau|A..D|nhap_ten> [all|band|shots=nam-34,nu-truoc,…] [low|high] [msaa]`. File `<nhãn>_<góc>.png`, không ghi đè; chụp xong tự gọi `make_comparison.py`. Mẹo khi Editor ở nền chưa nạp script mới: một request có nội dung không hợp lệ gửi cho tool đã biên dịch (vd. `Temp/VisualCapture.request` = `refresh-only`) sẽ kích refresh rồi báo FAIL mà không chạy gì.
- **Phím F12** (`Scripts/M6b/M6bDebugCapture.cs`, chỉ Editor và Development build) [code]: người dùng tự bấm; `ScreenCapture.CaptureScreenshot` chụp màn hình thật, có HUD và post-processing. Lưu vào `Previews/Current/F12` nếu thư mục Previews tồn tại (các build trước 2026-11-15 lưu vào `Previews/Current/Gameplay`), ngược lại `Application.persistentDataPath/Captures`; đổi bằng `-dd-capture-dir <đường dẫn>`. Tên file `<yyyyMMdd_HHmmss>_F12_<editor|exe>_<low|high>_<t..m..s|nomatch>_<rộng>x<cao>.png`. Không gửi gì qua mạng. Trong Editor, độ phân giải là của Game view.
