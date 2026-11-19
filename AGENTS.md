Luật đầy đủ nằm trong @CLAUDE.md và docs/; đọc chúng trước mỗi phiên.

# AGENTS.md — Quy tắc làm việc cho Dodge & Dislodge

Repo Unity 3D 1v1 online (PC Windows): **Unity 6000.6.5f1**, URP 17.6.0, NGO 2.13.3 (Distributed Authority), Multiplayer Services 2.3.3, UI Toolkit.
- Project Unity nằm ở `Dodge&Dislodge/` (`-projectPath` trỏ vào đây). Scene build duy nhất: `Dodge&Dislodge/Assets/Scenes/M6bFrontend.unity`.
- Trả lời người dùng và viết tài liệu bằng **tiếng Việt**; giữ nguyên tên code/file/symbol.
- **Không sửa hay xóa `CLAUDE.md`.** Khi tài liệu và code khác nhau, code/asset/scene ở revision hiện hành quyết định hành vi; nêu rõ chỗ lệch trước khi sửa.
- Cập nhật `docs/CURRENT.md` và doc chủ đề liên quan (`docs/ui.md`, `docs/graphics.md`, `docs/build-and-test.md`, `docs/networking.md`, ...) thay vì tạo báo cáo bàn giao rời.
- Đường dẫn chứa `&` (như `Dodge&Dislodge`, `F:\Dodge&Dislodge\...`): luôn đặt trong ngoặc kép; trong PowerShell dùng `-LiteralPath`.

## 1. Protocol mạng (hiện tại: 5)

- **Protocol hiện là 5**, nguồn duy nhất trong code là `M6bProjectTools.ProtocolVersion` (`Dodge&Dislodge/Assets/Editor/M6bProjectTools.cs`), phải khớp `NetworkConfig.ProtocolVersion` trong `Dodge&Dislodge/Assets/Scenes/M6bFrontend.unity`.
- **Các việc UI / hình ảnh không được đổi dữ liệu mạng** và giữ nguyên protocol 5.
- Chỉ nâng protocol khi đổi dữ liệu qua mạng (`NetworkVariable`, chữ ký RPC, struct `INetworkSerializable`/snapshot, network prefab/NetworkBehaviour). Không viết literal protocol trực tiếp trong C#.
- Nâng protocol **không chạy `Prepare`**: sửa hằng số trong `M6bProjectTools.cs`, sửa đúng trường `ProtocolVersion:` trong `M6bFrontend.unity`, chạy `python "Dodge&Dislodge/scripts/Validate-M6bSource.py"` phải ra `PASS protocol`.

## 2. Điều khiển Unity Editor & chống xung đột

- **Chỉ mở/đóng/refresh Editor qua** `powershell -File "Dodge&Dislodge/scripts/Editor-Control.ps1" -Action Status|Open|Refresh|Quit` và các request file `Temp/QuitEditor.request`, `Temp/EditorRefresh.request` (kết quả ở `Logs/*.result`).
- **Cấm tuyệt đối:** kill tiến trình `Unity.exe`; gửi phím/chuột; đưa cửa sổ lên trước hoặc thao tác cửa sổ trên máy người dùng.
- Nếu `Quit` bị Editor từ chối (mã thoát 2 — đang Play Mode hoặc có scene/prefab/asset chưa lưu), dừng lại và báo người dùng; không tự lưu hay bỏ thay đổi.
- **Không chạy `-batchmode` trên project đang mở trong Editor.** Kiểm tra tiến trình `Unity.exe` và `Temp/UnityLockfile` trước.
- **Không chạy công cụ ghi scene / `Prepare` / `Generate`** khi không được yêu cầu (`M6bProjectTools.RunChecks`/`BuildVerified`, `FemaleGameplayTools.Prepare`, `MaleRagdollV2Tools.Prepare`, `SessionFlowProductionTools.Run`, `GymArenaPolishTools`, `HudSceneLookTools`, `GraphicsQualityTools`, `GraphicsRefinementTools`, `LookdevSurfaceTools`, `HudArtTools`, các menu `Restore...`).
- **Giữ GUID/`.meta`**: luôn di chuyển/đổi tên/cập nhật asset kèm `.meta`; không sửa YAML reference bằng tay.

## 3. Bản sao kiểm tra `F:\DD_hudcheck_copy`

- Dùng bản sao project `F:\DD_hudcheck_copy` khi Editor chính đang bận (đang mở / Play Mode) hoặc khi chạy fixture/check có thể ghi tạm asset.
- Trước khi dùng, **đồng bộ đúng commit hiện tại** (kiểm tra 0 khác biệt `Assets/`), chỉ chép về các file nguồn thực sự cần (kèm `.meta`). Không chép ngược các thay đổi Unity tự serialize lại (URP/Graphics, `UnityConnectSettings.m_Enabled`).
- Luôn **báo rõ** trong báo cáo cuối lượt nếu bằng chứng/build chạy trên `F:\DD_hudcheck_copy` và nêu rõ commit đã đồng bộ.

## 4. Thay đổi hình ảnh, UI và ảnh tham chiếu

- **Camera, màu sân, ánh sáng, vật liệu, model nhân vật:** chỉ sửa khi người dùng ra lệnh rõ ràng cho đúng việc đó; nếu thấy lỗi chỉ báo cáo, không tự ý sửa.
- **Ảnh tham chiếu:** nằm ở `F:\Dodge&Dislodge\DodgeDislodge_Art\Preferences` (và concept trong `Dodge&Dislodge/docs/art-reference/`). Có ảnh tham chiếu thì làm thẳng theo đó.
- **Bắt buộc có ảnh TRƯỚC và SAU** cho mọi thay đổi hình ảnh đáng kể (màu, ánh sáng, vật liệu, model, UI, bối cảnh, hiệu ứng):
  - Thư mục lưu: `F:\Dodge&Dislodge\DodgeDislodge_Art\Previews\Current\NNN_<YYYY-MM-DD>_<mo-ta-khong-dau>` (**số tiếp theo sau `018`**, tức từ `019` trở đi; không thư mục con; không xóa, không ghi đè file cũ — bản thử đổi tên thành `nhap_<n>_<goc>.png`).
  - File bắt buộc: `truoc_<goc>.png`, `sau_<goc>.png`, `SO-SANH_<goc>.png` (ghép cạnh nhau có nhãn qua `tools/testing/make_comparison.py`; **thêm cột THAM CHIẾU** bằng `thamchieu_<goc>.png` nếu có ảnh tham chiếu), và `GHI-CHU.txt` (3–6 dòng tiếng Việt: đổi gì, thông số chính, commit, cách quay về).
  - Với UI/overlay: chụp kèm **bản 720p** (`<shot>-720p`) và chạy **kiểm tra bố cục tự động** (`LAYOUT` / `BUTTONS` trong `OverlayCapture`).
  - **Số lượng ảnh mặc định:** 3–5 ảnh (mặc định 3 ảnh mức High: `1start`, `3highflight`, `5items`; chỉ thêm tới tối đa 5 khi thay đổi thực sự cần).
  - Chụp từ trong Unity (`Temp/VisualCapture.request`, `Temp/OverlayCapture.request`, `Temp/CharacterCapture.request`) hoặc nhờ người dùng chụp F12 từ exe.

## 5. Build (cách A)

- Chỉ build khi người dùng yêu cầu.
- Dùng **cách A** (`DodgeDislodge.Editor.M6bCurrentBuildTools.Build` — không `Prepare`, chạy `M1CrouchRegressionChecks` + `M6bProjectTools.Validate`), Windows x64 **Development**, scene `M6bFrontend.unity`:
  - Editor đang mở: ghi đường dẫn đích vào `Temp/M6bCurrentBuild.request` (kết quả ở `Temp/M6bCurrentBuild.result`).
  - Editor đóng / bản sao: `-batchmode -quit -executeMethod DodgeDislodge.Editor.M6bCurrentBuildTools.Build -dd-build-output "Builds/M6bWindows_<yyyyMMdd>_<Tên>_v<NNN>"`.
- Luôn xuất ra **thư mục mới** trong `Dodge&Dislodge/Builds/`; **không xóa, không ghi đè build cũ**. Tránh `M6bProjectTools.BuildVerified` và `scripts/Build-M6bWindows.ps1`.

## 6. Commit & Bằng chứng

- Chỉ commit khi người dùng yêu cầu; **chia commit theo từng phần** (`tools:` / `ui:` / `ball:` / `look:` / `build:`...). **KHÔNG push.**
- **Bằng chứng phải đúng loại**, không thay thế lẫn nhau:
  1. Kiểm tra tĩnh / offline batchmode (`Validate-M6bSource.py`, `Test-JoinABSource.py`, `M1CrouchRegressionChecks`, `M6bProjectTools.Validate`)
  2. Play Mode scripted (`VisualCapture`, `OverlayCapture`, `SettingsCheck`, `CosmeticQualityCheck`, `AccessoryGameplay`...)
  3. Editor + Player cùng máy (localhost hoặc phòng cloud)
  4. Thao tác phím/chuột vật lý
  5. Online hai máy thật
- **Không báo PASS cho thứ chưa chạy**; chưa kiểm tra thì ghi rõ ở mục "Chưa kiểm tra".

## 7. Mẫu báo cáo cuối mỗi lượt (tiếng Việt)

1. **Tóm tắt**: đã làm gì, kết quả, quyết định cần người dùng (nếu có).
2. **File đã sửa**: danh sách đường dẫn (kể cả asset/`.meta`/scene) và lý do ngắn.
3. **Bằng chứng**: phân theo loại (tĩnh/batchmode, Play Mode scripted, Editor + Player, thao tác vật lý, hai máy thật), kèm lệnh/log/build; nếu có đổi hình ảnh, nêu đường dẫn thư mục lần sửa, danh sách `SO-SANH_*.png`, cách chụp (Editor Play Mode hay exe), độ phân giải và có post-processing hay không.
4. **Chưa kiểm tra**: mọi thứ chưa chạy hoặc chỉ suy luận.
5. **git status**: kết quả `git status --short` và nêu rõ đã commit hay chưa.
