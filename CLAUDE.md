# Dodge & Dislodge — hướng dẫn cho Claude Code

Game Unity 3D né/ném bóng, 1v1 online qua phòng riêng bằng mã, PC Windows. Người dùng làm một mình (code + Blender).
Trạng thái hiện hành: [docs/CURRENT.md](docs/CURRENT.md). Tài liệu theo chủ đề: mục "Tài liệu" cuối file.

## Quy tắc làm việc

- **Trả lời người dùng bằng tiếng Việt.** Tài liệu dự án viết tiếng Việt; tên code/file giữ nguyên.
- **Bằng chứng phải đúng loại.** Ghi rõ kết quả thuộc loại nào: kiểm tra offline/batchmode; Play Mode scripted; Editor + Player cùng máy (localhost hoặc phòng cloud thật); thao tác phím/chuột vật lý; online hai máy thật. Loại thấp hơn không thay loại cao hơn. **Không báo PASS cho thứ chưa chạy**; nếu chưa kiểm tra, ghi "chưa kiểm tra".
- **Không commit, không tạo build** nếu người dùng chưa yêu cầu. Không push.
- **Giữ build cũ.** Mỗi build mới vào thư mục mới trong `Dodge&Dislodge/Builds/`; không xóa/ghi đè build đối chứng.
- **Cập nhật [docs/CURRENT.md](docs/CURRENT.md)** (và doc chủ đề liên quan) thay vì tạo báo cáo bàn giao riêng cho từng việc.
- **Trước khi đụng camera, màu sân, ánh sáng, vật liệu hoặc model nhân vật**: đọc mục "Tạm hoãn" trong [docs/CURRENT.md](docs/CURRENT.md#tạm-hoãn-theo-quyết-định-người-dùng) và hỏi lại người dùng.
- Khi tài liệu và code khác nhau: code/asset/scene đúng revision quyết định hành vi; nêu chỗ khác trước khi sửa.

## Định dạng báo cáo cuối việc

1. **Tóm tắt**: đã làm gì, kết quả, quyết định cần người dùng.
2. **File đổi**: danh sách đường dẫn (kể cả asset/.meta/scene), lý do ngắn.
3. **Bằng chứng theo loại**: offline/batchmode · Play Mode scripted · Editor + Player cùng máy · thao tác vật lý · hai máy thật; mỗi dòng ghi lệnh/log/clip.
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

## Phiên bản (đã xác minh 2026-11-14)

Unity **6000.6.5f1** (`ProjectSettings/ProjectVersion.txt`) · NGO **2.13.3** · Unity Transport **6.6.0** (phụ thuộc gián tiếp, chỉ có trong `packages-lock.json`) · Multiplayer Services **2.3.3** · URP **17.6.0** (`Packages/manifest.json`, `packages-lock.json`).

**NetworkConfig.ProtocolVersion = 4**, khai báo trong `Assets/Scenes/M6bFrontend.unity` (khối `NetworkConfig:` của NetworkManager, hiện ở dòng 1443). Runtime không đặt giá trị này; chỉ scene và các công cụ Editor bên dưới.

## Protocol mạng

### Khi nào phải NÂNG protocol
Bất kỳ thay đổi nào tới dữ liệu đi qua mạng, không chỉ identity:
- thêm/xóa/đổi kiểu/đổi thứ tự `NetworkVariable` (vd. trên `M0aCapsule`);
- thêm/xóa/đổi chữ ký RPC;
- đổi struct `INetworkSerializable` / snapshot: `M0bMatchSnapshot`, `M0cRecoveryRules`, `M0dBallSnapshot`, `M1CrouchState`, `M1MovementSnapshot`, `M2LoopSnapshot`, `M3Snapshot`, `M4aSnapshot`, `M4bSnapshot`, `M4cSnapshot`;
- thêm/bớt network prefab hoặc NetworkBehaviour trên prefab mạng.

Build khác protocol bị NGO từ chối khi kết nối, nên hai peer phải cùng build.

### Cách nâng an toàn, KHÔNG chạy Prepare
Ví dụ 4 → 5. Đóng Unity Editor trước nếu sửa file bằng text.
1. **Scene:** `Dodge&Dislodge/Assets/Scenes/M6bFrontend.unity`, trường `ProtocolVersion: 4` dưới `NetworkConfig:` → `5`.
   Cách ưu tiên: mở scene trong Editor → chọn NetworkManager → NetworkConfig → Protocol Version → Save scene.
   Nếu sửa text: chỉ sửa đúng con số đó; `git diff` phải chỉ có một dòng thay đổi trong scene.
2. **Hằng số trong công cụ** (để công cụ không ghi đè ngược):
   - `Assets/Editor/M6bProjectTools.cs:34` — `NetworkConfig.ProtocolVersion=4` trong `Prepare()`.
   - `Assets/Editor/SessionFlowProductionTools.cs:22` — `ProtocolVersion=4` trong `Run()`; sửa cả chuỗi "protocol4" ở dòng 13 và 23.
   - `Assets/Editor/M6bCurrentBuildTools.cs:71` — chuỗi `M6b ProtocolVersion=4` trong manifest build.
3. Ghi lý do vào bảng lịch sử ở [docs/networking.md](docs/networking.md) và mục build trong CURRENT.md.
4. Build mới (khi được yêu cầu) vào thư mục mới; không ghép với build protocol cũ.

### ⚠ Công cụ HẠ protocol — không chạy
| Công cụ | Hạ về | Khi nào chạy | Hậu quả |
|---|---|---|---|
| `Assets/Editor/FemaleGameplayTools.cs` `Prepare()` (đặt ở dòng 51) | **2** | Chỉ khi ai đó gọi `Prepare()` (`-executeMethod` hoặc code); không có menu. `FemalePresentationTools` chỉ gọi `Validate()`. | Reimport model nữ, **ghi đè `Assets/Resources/FemaleCharacterVisual.prefab`** (đang dùng cho nữ) và `DD_Female_Ragdoll_v002.prefab`, rồi đặt protocol=2 và **lưu scene**. Nguy hiểm thật sự. |
| `Assets/Editor/MaleRagdollV2Tools.cs` `Prepare()` (đặt ở dòng 37) | **1** | Như trên. | Hiện bị chặn: dòng đầu ném lỗi vì `RagdollVisual_v002/DD_Male_RagdollVisual_v002.prefab` đã tồn tại. Nếu prefab đó bị đổi tên/xóa, tool sẽ tạo lại asset ragdoll nam rồi đặt protocol=1 và **lưu scene**. |

Hậu quả chung: scene bị hạ protocol âm thầm, không công cụ Validate nào bắt lỗi. Build từ scene đó sẽ không kết nối được với build protocol 4 và có thể ghép nhầm với build cũ. Nếu lỡ chạy: `git diff Dodge&Dislodge/Assets/Scenes/M6bFrontend.unity` rồi khôi phục.

Hai tool trên chỉ chạy khi có ai gọi `Prepare()`. Hai công cụ **tự chạy khi Editor đang mở** nếu có file yêu cầu là công cụ khác:
- `Temp/SessionFlowPrepare.request` → `SessionFlowProductionTools.Run()` (23 kiểm tra). Hàm này **ghi cứng protocol=4 rồi lưu scene**: sau khi nâng lên 5, một file request sẽ ghi ngược về 4. Cho tới khi có hằng số chung (backlog 1 trong CURRENT.md), phải sửa cả dòng 22 khi nâng protocol.
- `Temp/M6bCurrentBuild.request` (nội dung = thư mục đích) → build current saved scene.

## Quy tắc Unity

- **Không chạy `-batchmode` trên project đang mở trong Editor** (Unity khóa project; hai tiến trình cùng ghi Library/scene sẽ hỏng dữ liệu). Kiểm tra tiến trình `Unity.exe` trước.
- **Không chạy Prepare/Generate chỉ để mở, test hoặc build.** Prepare tái tạo scene/prefab/asset. `M6bProjectTools.RunChecks` và `BuildVerified` gọi `Prepare()` bên trong.
- **Bản sao project** cho batchmode hoặc fixture khi Editor đang mở hoặc khi công cụ có thể ghi đè: chép `Assets/`, `Packages/`, `ProjectSettings/` sang thư mục tạm ngoài repo, chạy Unity trên bản sao, chỉ chép lại các file nguồn thực sự đổi, rồi so hash phần còn lại. Unity có thể tự serialize lại cấu hình URP/Graphics và bật `UnityConnectSettings.m_Enabled` trong bản sao; không chép những thay đổi đó về. Dọn bản sao sau khi xong.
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
| [docs/CURRENT.md](docs/CURRENT.md) | Build mới nhất, bảng tính năng, chưa kiểm tra, tạm hoãn, backlog |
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
