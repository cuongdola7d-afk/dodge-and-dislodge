# Build, chạy hai peer và bộ kiểm tra

Đường dẫn tính từ `Dodge&Dislodge/` (thư mục project Unity) trừ khi ghi khác. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.
Quy tắc bắt buộc (không batchmode khi Editor đang mở, bản sao project, GUID/.meta, protocol): [../CLAUDE.md](../CLAUDE.md#quy-tắc-unity).

## Yêu cầu môi trường

- Unity **6000.6.5f1** (`ProjectSettings/ProjectVersion.txt`). Đường dẫn `Unity.exe`: xem dòng "Unity.exe trên máy chính" trong [../CLAUDE.md](../CLAUDE.md), mục "Lệnh thường dùng". Đường dẫn đó **chỉ đúng cho máy chính**; trên máy khác, hỏi người dùng. [code: ProjectVersion; máy chính: kiểm tra 2026-11-14]
- Python 3 (có sẵn) cho script kiểm tra tĩnh. Blender và ffmpeg **không có trên PATH**: dùng đường dẫn người dùng cung cấp.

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
| `M6bProjectTools.RunChecks` — M6a/M4 + M1/M2 regression + presentation | menu `M6b/Run offline checks` | **Có** (gọi `Prepare()`) | Chỉ trên bản sao project |
| Kiểm tra Play Mode (~35 file: `*NativeChecks`, `MainMenuChecks`, `RoomLobbyChecks`, `CharacterOutfitChecks`, `CharacterAccessoryChecks`, `M0aOfflinePlayCheck`…) | menu trong Editor đang mở; không chạy với `-quit` | Tùy file; nhiều cái tạo fixture | Cần Editor; nên dùng bản sao |
| `AccessoryGameplay` riêng (`Editor/CharacterAccessoryGameplayOnly.cs`) — phụ kiện owner/remote, ragdoll; host + client NGO loopback một tiến trình | Editor đang mở scene `M6bFrontend` đã lưu: tạo `Temp/AccessoryGameplayOnly.request`; kết quả `Temp/AccessoryGameplayOnly.result` | Không (chỉ ghi `Temp/`; khôi phục PlayerPrefs appearance) | Cần Editor |
| **`VisualCapture`** (`Editor/VisualCaptureTools.cs`) — bộ ảnh trước/sau của camera gameplay: mặc định 3 ảnh High (`1start`, `3highflight`, `5items`); chọn được trạng thái và mức; 1920×1080, không HUD | Editor đang mở scene `M6bFrontend` đã lưu: ghi `Temp/VisualCapture.request` với `<việc> <before/after> [low/high/both] [all hoặc danh sách trạng thái]`; kết quả `Temp/VisualCapture.result` | Không ghi asset/scene; ghi PNG mới vào thư mục Previews; khôi phục PlayerPrefs và Low/High | Cần Editor |
| **`CharacterCapture`** (`Editor/CharacterCaptureTools.cs`) — ảnh preview màn Character: nam/nữ chính diện, 3/4, cận đầu, và 2 ảnh cận băng đô (2×) | Editor đang mở scene `M6bFrontend` đã lưu: ghi `Temp/CharacterCapture.request` với `<việc> <before/after> [all/band] [low/high] [msaa]`; kết quả `Temp/CharacterCapture.result` | Không ghi asset/scene; chỉ đổi bản nháp chưa lưu của màn Character; ghi PNG mới vào thư mục Previews | Cần Editor |
| Menu "Current Main Menu" / "Current Character UI" | `Editor/MainMenuLiveCheck.cs`, `Editor/CharacterLiveChecks.cs` | Không (Play Mode) | Cần Editor |
| `scripts/Capture-M6aRelayTrace.ps1`, `Collect-M4cNetworkLogs.ps1` | cần exe hoặc Editor.log | Không | Khi có log |
| `tools/testing/Invoke-SessionFlowInput.ps1` | cần PID của Player và Editor đang chạy | Không | Khi đang test |
| `tools/testing/summarize_session_flow.py`, `assemble_session_flow_video.py` | Python; video cần ffmpeg | Không | Một phần |

Không có test Unity Test Framework: gói `com.unity.test-framework` có trong manifest nhưng không có asmdef/thư mục Tests. [code]
Có 58 menu `Dodge & Dislodge/...`, phần lớn là Open/Validate/Prepare/Build của các mốc cũ M0a–M4c. **Không bấm Prepare hay Build của mốc cũ.**

## Bản sao project (cho fixture, Prepare, batchmode khi Editor đang mở)

1. Chép `Assets/`, `Packages/`, `ProjectSettings/` sang thư mục tạm ngoài repo (không chép `Library/`, `Builds/`, hoặc dùng cache sạch).
2. Chạy Unity với `-projectPath` của bản sao.
3. Chỉ chép lại các file nguồn đã thay đổi có chủ đích (kèm `.meta`); so SHA256 với phần còn lại của project gốc.
4. Bỏ qua những thứ Unity tự serialize lại trong bản sao (URP/Graphics, `UnityConnectSettings.m_Enabled`).
5. Dọn bản sao, raw capture và log tạm sau khi xong. [docs: quy trình đã dùng ở các lượt Heal/HUD/Graphics]

## Ảnh và video trước/sau cho thay đổi hình ảnh

Bắt buộc sau mỗi lần sửa đáng kể về hình ảnh: màu, ánh sáng, vật liệu, model, UI, bối cảnh, hiệu ứng. Sửa logic mà không đổi hình ảnh thì không cần. [quy tắc người dùng 2026-11-15]

- **Nơi lưu:** `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current/Gameplay` (ngoài repo; tạo nếu chưa có). Đây là ngoại lệ đã được cho phép của quy tắc "xin phép trước khi ghi vào thư mục art": chỉ thêm file mới, không sửa hay xóa file có sẵn.
- **Cặp TRƯỚC/SAU:** cùng góc camera, cùng độ phân giải, cùng thời điểm hoặc trạng thái trong trận, cùng mức Low/High, cùng nhân vật và trang phục. Ảnh TRƯỚC phải chụp **trước khi sửa** (hoặc từ commit/build trước đó).
- **Số ảnh:** mặc định 3 ảnh mức High: `1start` (xuất phát), `3highflight` (bóng HIGH đang bay), `5items` (vật phẩm). Chỉ chụp thêm khi thay đổi thực sự cần, tối đa 5 trạng thái: đụng nhân vật thì thêm `4ragdoll` hoặc `2holdrun`; đổi riêng cho Low thì thêm Low. Ảnh trước và sau phải cùng bộ trạng thái và mức. [quy tắc người dùng 2026-11-15]
- **Tên file:** `YYYYMMDD_<việc>_<before|after>_<góc>_v001.png`; video `.mp4`. Không ghi đè file cũ; trùng tên thì tăng `v002`. Các file cũ trong thư mục đặt tên kiểu khác, giữ nguyên.
- **Cách chụp:** từ bên trong Unity (Play Mode có script, `ScreenCapture`, render request, Recorder nếu sau này cài) hoặc nhờ người dùng chụp từ exe. **Không điều khiển phím, chuột hay cửa sổ trên máy người dùng.**
- **Báo cáo cuối việc** phải liệt kê đường dẫn từng ảnh/video, kèm: chụp trong Editor Play Mode hay exe build; độ phân giải; có post-processing hay không. Ảnh chụp trong Editor có thể khác exe (render request ngoài màn hình, Game view, Development build), nên luôn ghi rõ nguồn.
- **Công cụ hiện có** (2026-11-15) [code]: gói Unity Recorder **không có** trong `Packages/manifest.json`; module `screencapture` có sẵn. ffmpeg không có trên PATH và không còn trong `_art_staging`; các script `tools/art/encode_*.py`, `tools/testing/assemble_session_flow_video.py` cần đường dẫn ffmpeg do người dùng cung cấp. Lớp chụp runtime có sẵn: `Scripts/M1/M1GameplayTrialCapture.cs` (camera gameplay thật, ghép lớp HUD, PNG/JPG, 24 khung/giây), `Scripts/M6b/SessionFlowCapture.cs`, `Scripts/M6a/RoomLobbyRecorder.cs`; phần lớn luồng `Temp/*.request` đang chụp ảnh đều gọi `Prepare` hoặc ghi asset, nên không dùng lại nguyên trạng.
- **`Temp/VisualCapture.request`** [code]: ảnh render ngoài màn hình của camera gameplay thật trong Editor Play Mode, góc nhìn host của fixture loopback một tiến trình; nhân vật cố định (trái: nam, `hair.soft_mullet.brown.v1`, `outfit.navy_tracksuit.male.v1`, `accessory.headphones.v1`; phải: nữ, `hair.double_bubble_braids.brown.v1`, `outfit.coral_hoodie.female.v1`, `accessory.gold_chain.v1`). Request: `<việc> <before|after> [low|high|both] [all|1start,2holdrun,3highflight,4ragdoll,5items]`; bỏ trống hai phần cuối thì là `high` và `1start,3highflight,5items`. Tool tự `AssetDatabase.Refresh()` trước khi vào Play Mode. Tên file `YYYYMMDD_<việc>_<before|after>_gameplay-<low|high>-<trạng thái>_vNNN.png`. Trạng thái không dựng được sẽ bị bỏ và ghi lý do trong `.result`; `.result` cũng ghi phép đo post-processing (so ảnh khi bật/tắt Volume). Vật phẩm được đặt bằng luật spawn thật vào snapshot, nhưng bộ sinh/nhặt vật phẩm theo thời gian không chạy trong fixture. **Không phải exe, không có HUD.**
- **`Temp/CharacterCapture.request`** [code]: chụp preview của màn Character (đèn, camera và chuỗi vật liệu riêng của preview) ở 1920×1080 trên nền phẳng; nhân vật dùng tóc và outfit mặc định, không phụ kiện; hai ảnh cận băng đô dùng nam tóc Curls. Tên file `YYYYMMDD_<việc>_<before|after>_character-<shot>_vNNN.png`. Tool tự `AssetDatabase.Refresh()` trước khi vào Play Mode. Mẹo khi Editor ở nền chưa nạp script mới: một request có nội dung không hợp lệ gửi cho tool đã biên dịch (vd. `Temp/VisualCapture.request` = `refresh-only`) sẽ kích refresh rồi báo FAIL mà không chạy gì.
- **Phím F12** (`Scripts/M6b/M6bDebugCapture.cs`, chỉ Editor và Development build) [code]: người dùng tự bấm; `ScreenCapture.CaptureScreenshot` chụp màn hình thật, có HUD và post-processing. Lưu vào thư mục Previews nếu tồn tại, ngược lại `Application.persistentDataPath/Captures`; đổi bằng `-dd-capture-dir <đường dẫn>`. Tên file `<yyyyMMdd_HHmmss>_F12_<editor|exe>_<low|high>_<t..m..s|nomatch>_<rộng>x<cao>.png`. Không gửi gì qua mạng. Trong Editor, độ phân giải là của Game view.
