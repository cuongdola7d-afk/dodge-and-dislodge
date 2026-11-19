# Dodge & Dislodge — hướng dẫn cho Claude Code

Game Unity 3D né/ném bóng, 1v1 online qua phòng riêng bằng mã, PC Windows. Người dùng làm một mình (code + Blender).
Trạng thái hiện hành: [docs/CURRENT.md](docs/CURRENT.md). Tài liệu theo chủ đề: mục "Tài liệu" cuối file.

## Quy tắc làm việc

- **Trả lời người dùng bằng tiếng Việt.** Tài liệu dự án viết tiếng Việt; tên code/file giữ nguyên.
- **Bằng chứng phải đúng loại.** Ghi rõ kết quả thuộc loại nào: kiểm tra offline/batchmode; Play Mode scripted; Editor + Player cùng máy (localhost hoặc phòng cloud thật); thao tác phím/chuột vật lý; online hai máy thật. Loại thấp hơn không thay loại cao hơn. **Không báo PASS cho thứ chưa chạy**; nếu chưa kiểm tra, ghi "chưa kiểm tra".
- **Không commit, không tạo build** nếu người dùng chưa yêu cầu. **Cấm tự chạy** `git push`, `git reset --hard`, `git clean`, `git checkout -- <file>`, và **cấm xóa file ngoài phạm vi việc được giao**.
- **Giữ build cũ.** Mỗi build mới vào thư mục mới trong `Dodge&Dislodge/Builds/`; không xóa/ghi đè build cũ đối chứng.
- **Cập nhật [docs/CURRENT.md](docs/CURRENT.md)** (và doc chủ đề liên quan) thay vì tạo báo cáo bàn giao riêng cho từng việc.
- **Camera, màu sân, ánh sáng, vật liệu, model nhân vật: chỉ sửa khi người dùng ra lệnh rõ ràng cho đúng việc đó.** Không tự ý sửa, kể cả khi thấy lỗi; chỉ báo cáo. Xem [docs/CURRENT.md](docs/CURRENT.md#hình-ảnh-chỉ-sửa-khi-được-yêu-cầu).
- **Không gửi phím, chuột, không đưa cửa sổ lên trước hay thao tác cửa sổ trên máy người dùng.** Người dùng không sửa Unity khi AI đang làm việc; được **tự mở/đóng Unity Editor** khi cần (batchmode, nạp code), không cần hỏi, qua `Dodge&Dislodge/scripts/Editor-Control.ps1`. Đóng Editor: trước tiên dùng cách an toàn (`-Action Quit` / `Temp/QuitEditor.request`); nếu Editor từ chối đóng (đang Play Mode, có thay đổi chưa lưu) hoặc không phản hồi sau khoảng 60 s thì **được kill tiến trình Unity** qua `-Action ForceQuit` sau khi kiểm tra Unity không đang biên dịch/import asset, xóa `Temp/UnityLockfile` nếu còn, và **ghi rõ trong báo cáo: đã kill, lúc nào, vì sao** (xem mục "Quy tắc Unity"). Chỉ dừng hỏi người dùng khi bị chặn thật: Unity vẫn đang compile/import quá thời gian chờ, lỗi license hoặc lỗi biên dịch.
- **Sửa hình ảnh đáng kể phải có ảnh TRƯỚC và SAU** (màu, ánh sáng, vật liệu, model, UI, bối cảnh, hiệu ứng). Mỗi lần sửa (mỗi lượt có commit) là **một thư mục** trong `F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current` (ngoài repo): `<NNN>_<YYYY-MM-DD>_<mo-ta-khong-dau>`, số tăng dần, không thư mục con. Trong đó: `truoc_<goc>.png`, `sau_<goc>.png`, `nhap_<n>_<goc>.png` (bản thử bị bỏ), `SO-SANH_<goc>.png` (ảnh ghép có nhãn, thứ người dùng xem), `GHI-CHU.txt` (3–6 dòng tiếng Việt: đổi gì, thông số chính, commit, cách quay về). Ảnh F12 vào `F12/`, ảnh không thuộc lần sửa nào vào `_cu/`. Trong thư mục này được di chuyển và đổi tên, **không xóa, không ghi đè**. Mặc định chỉ 3 ảnh mức High (`1start`, `3highflight`, `5items`); chỉ thêm khi thay đổi thực sự cần. Chụp từ trong Unity hoặc nhờ người dùng chụp từ exe. Sửa logic không đổi hình ảnh thì không cần. Chi tiết: [docs/build-and-test.md](docs/build-and-test.md), mục "Ảnh và video trước/sau".
- Khi tài liệu và code khác nhau: code/asset/scene đúng revision quyết định hành vi; nêu chỗ khác trước khi sửa.

## Định dạng báo cáo cuối việc

1. **Tóm tắt**: đã làm gì, kết quả, quyết định cần người dùng.
2. **File đổi**: danh sách đường dẫn (kể cả asset/.meta/scene), lý do ngắn.
3. **Bằng chứng theo loại**: offline/batchmode · Play Mode scripted · Editor + Player cùng máy · thao tác vật lý · hai máy thật; mỗi dòng ghi lệnh/log/clip. Việc có đổi hình ảnh: chỉ đưa đường dẫn thư mục lần sửa và các file `SO-SANH_*.png`, kèm cách chụp (Editor Play Mode hay exe build), độ phân giải, có post-processing hay không.
4. **Chưa kiểm tra**: những gì chưa chạy hoặc chỉ suy luận; không gộp vào PASS.
5. **git status**: kết quả `git status --short`; nêu rõ đã commit hay chưa.

## Bố cục repo

| Đường dẫn | Nội dung |
|---|---|
| `Dodge&Dislodge/` | **Project Unity** (Assets, Packages, ProjectSettings). Chạy lệnh Unity với `-projectPath` trỏ vào đây. |
| `Dodge&Dislodge/Assets/Scripts/{M0a…M6b}` | Runtime C#, namespace `DodgeDislodge.<Mốc>` |
| `Dodge&Dislodge/Assets/Editor/` | Công cụ Prepare/Validate/Checks/Build, namespace `DodgeDislodge.Editor` |
| `Dodge&Dislodge/scripts/` | PowerShell/Python: build, kiểm tra source tĩnh |
| `Dodge&Dislodge/docs/` | Tài liệu theo mốc M0–M6b (lịch sử), xem [docs/milestones.md](docs/milestones.md) |
| `docs/` | Tài liệu hiện hành (file này trỏ tới) và `docs/archive/` |
| `tools/art/`, `tools/testing/` | Script Blender/ffmpeg và công cụ quay bằng chứng |
| `_art_staging/`, `_art_archive/` | Bị gitignore; vùng tạm của art |
| `F:/Dodge&Dislodge/DodgeDislodge_Art/` | **Ngoài repo**: nguồn Blender, Exports, Previews. Xem [docs/art-pipeline.md](docs/art-pipeline.md) |

Scene duy nhất được build: `Assets/Scenes/M6bFrontend.unity`. Player prefab: `Assets/M1/M1Player.prefab`.
Tên mốc (M0a, M1, M4c…) là lịch sử, **không phải code chết**: M6b chạy trên `M0a.M0aCapsule` (player/identity), `M0a.M0aSessionController` (phòng), `M0b` (match/clock), `M0d` (bóng), `M1` (di chuyển/nhân vật), `M4b` (vật phẩm), `M4c` (co sân).

## Phiên bản (đã xác minh 2026-11-14; protocol 2026-11-15)

Unity **6000.6.5f1** (`ProjectSettings/ProjectVersion.txt`) · NGO **2.13.3** · Unity Transport **6.6.0** (phụ thuộc gián tiếp, chỉ có trong `packages-lock.json`) · Multiplayer Services **2.3.3** · URP **17.6.0** (`Packages/manifest.json`, `packages-lock.json`).

**NetworkConfig.ProtocolVersion = 5**, khai báo trong `Assets/Scenes/M6bFrontend.unity` (khối `NetworkConfig:` của NetworkManager, hiện ở dòng 1443). Nguồn duy nhất trong code: `M6bProjectTools.ProtocolVersion` (Editor); runtime không đặt giá trị này.

## Protocol mạng

### Khi nào phải NÂNG protocol
Bất kỳ thay đổi nào tới dữ liệu đi qua mạng, không chỉ identity:
- thêm/xóa/đổi kiểu/đổi thứ tự `NetworkVariable` (vd. trên `M0aCapsule`);
- thêm/xóa/đổi chữ ký RPC;
- đổi struct `INetworkSerializable` / snapshot: `M0bMatchSnapshot`, `M0cRecoveryRules`, `M0dBallSnapshot`, `M1CrouchState`, `M1MovementSnapshot`, `M2LoopSnapshot`, `M3Snapshot`, `M4aSnapshot`, `M4bSnapshot`, `M4cSnapshot`;
- thêm/bớt network prefab hoặc NetworkBehaviour trên prefab mạng.

Build khác protocol bị NGO từ chối khi kết nối, nên hai peer phải cùng build.

### Cách nâng an toàn, KHÔNG chạy Prepare
Nguồn duy nhất: **`M6bProjectTools.ProtocolVersion`** (`const ushort`) trong `Dodge&Dislodge/Assets/Editor/M6bProjectTools.cs`. Mọi công cụ Editor ghi/báo protocol đều đọc hằng số này: `M6bProjectTools.Prepare`/`Validate`, `SessionFlowProductionTools.Run`, manifest của `M6bCurrentBuildTools`, `FemaleGameplayTools`, `MaleRagdollV2Tools`. Ví dụ 4 → 5:
1. Sửa **một chỗ**: `public const ushort ProtocolVersion = 5;` trong `M6bProjectTools.cs`.
2. Sửa scene cho khớp: `Dodge&Dislodge/Assets/Scenes/M6bFrontend.unity`, trường `ProtocolVersion:` dưới `NetworkConfig:`. Cách ưu tiên: mở scene trong Editor → NetworkManager → NetworkConfig → Protocol Version → Save. Nếu sửa text (Editor đóng): chỉ đổi đúng con số; `git diff` của scene phải chỉ có một dòng.
3. Chạy `python "Dodge&Dislodge/scripts/Validate-M6bSource.py"`: phải ra `PASS protocol`. Script fail (exit 1, nêu file:dòng và giá trị) nếu scene hoặc bất kỳ literal protocol nào trong C# khác hằng số, hoặc có hơn một hằng số. `M6bProjectTools.Validate` (chạy trước mỗi build current saved scene) cũng từ chối khi scene ≠ hằng số.
4. Ghi lý do vào bảng lịch sử ở [docs/networking.md](docs/networking.md) và mục build trong CURRENT.md.
5. Build mới (khi được yêu cầu) vào thư mục mới; không ghép với build protocol cũ.

Không viết số protocol trực tiếp trong C#; luôn dùng `M6bProjectTools.ProtocolVersion`.

### ⚠ Công cụ ghi scene / tự chạy — không chạy nếu không được yêu cầu
| Công cụ | Khi nào chạy | Protocol | Hành vi nguy hiểm còn lại |
|---|---|---|---|
| `Assets/Editor/FemaleGameplayTools.cs` `Prepare()` | Chỉ khi có ai gọi `Prepare()`; không có menu | Ghi hằng số chung (trước đây hạ về **2**) | Reimport model nữ, **ghi đè `Assets/Resources/FemaleCharacterVisual.prefab`** (đang dùng) và `DD_Female_Ragdoll_v002.prefab`, ghi đè material, rồi lưu scene. |
| `Assets/Editor/MaleRagdollV2Tools.cs` `Prepare()` | Như trên | Ghi hằng số chung (trước đây hạ về **1**) | Hiện bị chặn ở dòng đầu vì `RagdollVisual_v002/DD_Male_RagdollVisual_v002.prefab` đã có; nếu prefab đó mất, tool tạo lại asset ragdoll nam, ghi `M3ModelSettings` rồi lưu scene. |
| `SessionFlowProductionTools.Run()` | **Tự chạy** khi Editor mở và có `Temp/SessionFlowPrepare.request` | Ghi hằng số chung | Luôn lưu lại scene `M6bFrontend`. |
| `M6bCurrentBuildTools` | **Tự chạy** khi có `Temp/M6bCurrentBuild.request` (nội dung = thư mục đích) | Ghi hằng số vào manifest | Build Player (chỉ khi được yêu cầu). |
| `M6bProjectTools.RunChecks` / `BuildVerified` | Menu `M6b/Run offline checks`, `M6b/Build Windows` | Qua `Prepare()` | `Prepare()` ghi lại scene và Build Settings; `BuildVerified` **ghi đè thư mục cố định `Builds/M6bWindows/`**. |
| Menu `Arena/Restore saved v002 look` (`GymArenaPolishTools.RestoreV002`) | Menu | **Lùi về 2** | Chép scene rollback protocol 2 **đè lên `M6bFrontend.unity`**. |
| Menu `Arena/Use saved v003 look`; `GymArenaPolishTools.Prepare`/`PrepareAndCheck`; `GymArenaChecks.FinishGym` | Menu / gọi hàm | — | Dựng lại hoặc thay sân, đặt lại màu vật liệu, cookie, reflection, camera; ghi đè `SchoolGym_v003.prefab`; lưu scene. |
| `HudSceneLookTools.Generate`; `GraphicsQualityTools.CreateAssets` (menu `Graphics/Create or update High assets`); `GraphicsRefinementTools.Generate`; `LookdevSurfaceTools.Generate`; menu `Graphics/Restore refinement v001` | Menu / gọi hàm | — | Ghi đè màu vật liệu sân, grading, lighting, profile Low/High và refinement. Chi tiết: [docs/graphics.md](docs/graphics.md). |

Nếu lỡ chạy công cụ ghi scene: `git diff "Dodge&Dislodge/Assets/Scenes/M6bFrontend.unity"` rồi báo người dùng trước khi khôi phục.

## Quy tắc Unity

- **Không chạy `-batchmode` trên project đang mở trong Editor** (Unity khóa project; hai tiến trình cùng ghi Library/scene sẽ hỏng dữ liệu). Kiểm tra tiến trình `Unity.exe` trước.
- **Mở/đóng/refresh Editor** (từ thư mục repo): `powershell -File "Dodge&Dislodge/scripts/Editor-Control.ps1" -Action Status|Open|Refresh|Quit|ForceQuit`. `Open` chạy `Unity.exe -projectPath` (cửa sổ thu nhỏ) và chờ đến khi Editor biên dịch xong và trả lời request. `Refresh` = `AssetDatabase.Refresh` từ trong Unity, chờ biên dịch/nạp code xong. `Quit` ghi `Temp/QuitEditor.request` (an toàn); nếu sạch thì `EditorApplication.Exit(0)` và chờ tiến trình thoát + `Temp/UnityLockfile` biến mất. Nếu Editor từ chối đóng (đang Play Mode, có thay đổi chưa lưu) hoặc không phản hồi sau khoảng 60 s thì dùng **`-Action ForceQuit`** (quyết định 2026-11-19): thử `QuitEditor` trước → chờ Unity không đang biên dịch/import asset (xem `Logs/Editor.log`) → `Stop-Process` → xóa `Temp/UnityLockfile` nếu còn → ghi rõ trong báo cáo đã kill lúc nào và vì sao. Chi tiết: [docs/build-and-test.md](docs/build-and-test.md#mở-đóng-và-refresh-editor).
- **Không chạy Prepare/Generate chỉ để mở, test hoặc build.** Prepare tái tạo scene/prefab/asset. `M6bProjectTools.RunChecks` và `BuildVerified` gọi `Prepare()` bên trong.
- **Build:** chỉ dùng `M6bCurrentBuildTools.Build` vào thư mục mới (`-dd-build-output`, tool từ chối thư mục đã tồn tại). **Không dùng `BuildVerified`** / `scripts/Build-M6bWindows.ps1`: chúng chạy Prepare và ghi đè thư mục cố định `Builds/M6bWindows/`.
- **Chạy trực tiếp trên repo chính (bỏ bản sao `F:\DD_hudcheck_copy`, quyết định 2026-11-19):** mọi ảnh, test, Play Mode scripted và build chạy trực tiếp trên project chính `Dodge&Dislodge/`. Thư mục `F:\DD_hudcheck_copy` đã ngừng dùng — **không xóa**, để người dùng tự xóa.
- **Giữ GUID/.meta:** luôn di chuyển, đổi tên hoặc thay nội dung asset cùng file `.meta`. Khi cập nhật mesh/FBX, ghi đè đúng đường dẫn cũ để giữ GUID và reference (tên thư mục `_v001` không có nghĩa nội dung là v001). Không sửa reference trong YAML scene/prefab bằng tay.
- Thư mục art ngoài repo `F:/Dodge&Dislodge/DodgeDislodge_Art`: chỉ đọc khi cần nguồn/export/preview; xin phép trước khi ghi. Đường dẫn có `&`, nên luôn đặt trong ngoặc kép.
- Shell: đường dẫn có `&` — trong PowerShell luôn đặt trong ngoặc kép, dùng `-LiteralPath`.

## Lệnh thường dùng (chi tiết: [docs/build-and-test.md](docs/build-and-test.md))

Unity.exe trên máy chính: `F:\Unity\6000.6.5f1\Editor\Unity.exe` (ProductVersion `6000.6.5f1_3ff58d469c8a`, khớp `ProjectVersion.txt`). Chỉ chạy kiểm tra/build khi người dùng yêu cầu.

```powershell
# Kiểm tra source tĩnh, không cần Unity
python "Dodge&Dislodge/scripts/Validate-M6bSource.py"
python "Dodge&Dislodge/scripts/Test-JoinABSource.py"

# Kiểm tra offline trong Unity (Editor phải đóng; KHÔNG ghi scene)
& "F:\Unity\6000.6.5f1\Editor\Unity.exe" -batchmode -quit -projectPath "Dodge&Dislodge" -executeMethod DodgeDislodge.Editor.M1CrouchRegressionChecks.Run -logFile "Dodge&Dislodge/Logs/crouch-check.log"

# Build hiện hành, không Prepare, vào thư mục mới (chỉ khi được yêu cầu)
& "F:\Unity\6000.6.5f1\Editor\Unity.exe" -batchmode -quit -projectPath "Dodge&Dislodge" -executeMethod DodgeDislodge.Editor.M6bCurrentBuildTools.Build -dd-build-output "Builds/M6bWindows_<yyyyMMdd>_<Tên>_v001" -logFile "Dodge&Dislodge/Logs/M6b/<Tên>-build.log"
```

## Tài liệu

| File | Nội dung |
|---|---|
| [docs/CURRENT.md](docs/CURRENT.md) | Build mới nhất, bảng tính năng, chưa kiểm tra, quy tắc hình ảnh, còn thiếu, tạm hoãn, backlog |
| [docs/networking.md](docs/networking.md) | Session DA, identity, lịch sử protocol, SessionFlow |
| [docs/characters.md](docs/characters.md) | Tóc, outfit, phụ kiện, lưu appearance |
| [docs/ui.md](docs/ui.md) | Play UI, Room Lobby, HUD, font, name tag |
| [docs/gameplay.md](docs/gameplay.md) | Phím, di chuyển, vật phẩm, co sân |
| [docs/graphics.md](docs/graphics.md) | Low/High, ánh sáng, khán giả, sân |
| [docs/build-and-test.md](docs/build-and-test.md) | Build, manifest, chạy hai peer, danh sách kiểm tra |
| [docs/art-pipeline.md](docs/art-pipeline.md) | Blender, export, animation dùng chung, outfit/phụ kiện |
| [docs/milestones.md](docs/milestones.md) | Mục lục tài liệu mốc trong `Dodge&Dislodge/docs/` |
| [docs/archive/](docs/archive/) | Bản nguyên văn cũ: `CURRENT_2026-11-13.md`, `session-flow-v001.md` |

Quy ước tài liệu: CURRENT.md chỉ chứa trạng thái hiện hành, ngắn. Chi tiết, số đo, lịch sử phiên bản vào doc chủ đề. Khi thay hẳn một doc, chép bản cũ nguyên văn vào `docs/archive/<tên>_<yyyy-mm-dd>.md`. Mỗi số liệu ghi kèm nguồn (`path:line` hoặc asset) hoặc nhãn *(chỉ theo docs)*.
