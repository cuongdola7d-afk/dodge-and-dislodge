# Xác minh tóc crouch: Play Mode và preview v002

Ngày 2026-10-17. Dùng Unity **6000.6.5f1**, project art `F:/Dodge&Dislodge/DodgeDislodge_Art/UnityPreview/DD_Male_ExportTrial_v001`, scene **`Assets/Scenes/DD_Male_CrouchFlow_v002.unity`**, model/FBX **v011**, adapter **`M1CrouchVisual`**. Không tạo pose, rig hoặc model mới.

> Cập nhật sau lượt này: đã có [gameplay visual trial v001](male-gameplay-integration-v001.md) trên prefab player chính, với kiểm tra scripted và NGO/UTP loopback. Phạm vi input Play Mode được báo cáo dưới đây vẫn là art viewer; không dùng nó để suy rằng input thật hoặc online của player mới đã đạt.

**Kết luận:** đã tái hiện tóc treo trong đường quay Editor `SubmitRenderRequest` với đúng cờ ban đầu của scene. Không tái hiện lỗi khi bấm Ctrl/đổi tóc trong Play Mode bình thường với vòng cấu hình adapter cũ được khôi phục để đối chứng. Adapter v002 đã qua lượt kiểm tra Play Mode đầy đủ; không cần sửa model, weight, rest pose hoặc action.

## Nguyên nhân và đường chạy

- `Assets/Scripts/DDCrouchPreview.cs`, **`SelectHair()`**, ẩn tóc bằng **`renderer.gameObject.SetActive(false)`**. Renderer nằm dưới GameObject inactive; không phải chỉ `Renderer.enabled=false`.
- `Assets/Gameplay/M1/M1CrouchVisual.cs`, **`Sample()`**, tạo một manual PlayableGraph ở lần gọi đầu. Vòng cũ dùng `Character.GetComponentsInChildren<SkinnedMeshRenderer>()`, nên bỏ qua tóc inactive khi cấu hình cập nhật skinning. Cùng adapter trong repository là [`M1CrouchVisual.cs`](../Dodge&Dislodge/Assets/Scripts/M1/M1CrouchVisual.cs).
- Cụ thể, tất cả năm renderer trong scene đã serialize **`updateWhenOffscreen=true`**; `forceMatrixRecalculationPerRender` được đọc là **false** trước khởi tạo. Tóc active được vòng cũ bật force-matrix; tóc inactive thì không. Không được nói cả hai cờ của mọi tóc cũ đều false.
- `Assets/Editor/DDCrouchBuilderV002.cs`, **`Capture()`/`Render()`**, gọi `preview.Tick(...)` trực tiếp rồi dùng **`RenderPipeline.SubmitRenderRequest`** để quay ngoài vòng Play Mode bình thường. Skinning GPU có thể giữ ma trận cũ dù `graph.Evaluate(0)` đã đổi Head và CPU `BakeMesh` trả geometry đúng.
- Bản sửa `Sample()` dùng **`GetComponentsInChildren<SkinnedMeshRenderer>(true)`**, bật `updateWhenOffscreen` và `forceMatrixRecalculationPerRender` cho cả lựa chọn đang ẩn ngay khi graph khởi tạo. Bản sửa nằm trong adapter runtime; bộ quay Play Mode mới không làm thao tác này thay adapter.

Đây là thiếu sót cấu hình renderer trong **adapter preview**, biểu hiện được xác nhận ở **đường quay Editor thủ công**. Chưa thấy lỗi binding/model/rig. Không đồng nhất đường quay đó với normal Play Mode, cũng không bảo đảm mọi môi trường render khác đều giống phép đối chứng này.

Đường Ctrl đã thử là **`DDCrouchPreview.Update → Tick → M1MovementRules.Step → Evaluate → M1CrouchVisual.Sample`**. `Movement` của adapter trong scene art chưa gán network player; nhánh `M1CrouchVisual.LateUpdate` đọc snapshot player chính chưa được kiểm tra ở đây. Character transform được phép xoay theo aim; Root bone giữ transform local cố định.

## Đối chứng có kiểm soát

| Đường chạy | Thiết lập | Kết quả |
|---|---|---|
| Editor capture, cờ scene cũ thực tế | Mohawk: offscreen=true, force=false; không tắt nhân tạo cả hai cờ | Đỉnh GPU **419 px**, CPU dự kiến **338,977 px** |
| Cùng pose/camera, đổi riêng cờ cập nhật | offscreen=true, force=true | Đỉnh GPU **338 px**; geometry không cần sửa |
| Normal Play Mode, khôi phục vòng active-only cũ | Tóc thay thế force=false; offscreen=true; Ctrl/H qua input hệ điều hành | Không treo; sai lệch đỉnh tối đa **3,283 px** trong 60 frame kiểm tra, không phải lệch ~80 px |
| Normal Play Mode, adapter v002 | Cả tóc inactive được cấu hình | Sai lệch đỉnh tối đa **1,800 px**, 354 frame trong **14,665 s** của lượt diagnostic đầy đủ |

Đối chứng cũ khôi phục **riêng vòng khởi tạo active-only** trong bản sao adapter của project art, compile xong rồi mở lại scene/Play Mode. Sau phép thử đã khôi phục file đúng với repository, đối chiếu SHA-256 trùng nhau. Đây là đối chứng tái dựng code cũ dưới cùng scene/model, không phải tuyên bố chạy một build v001 nguyên trạng.

Trước restart, project art có **`activeInputHandler: 0`**. Viewer đọc `Keyboard.current` nên đường Ctrl cũ chưa đủ điều kiện kiểm tra. Người dùng đã bấm Enable Restart; project art hiện **2 (Both)**, keyboard được runtime ghi nhận. **ProjectSettings gameplay không đổi**. Vì vậy câu trả lời chính xác là: dưới cấu hình input đã bật, vòng adapter cũ không tái hiện lỗi tóc trong các thao tác trực tiếp đã thử; chưa thể dùng cấu hình input cũ bị vô hiệu hóa để kết luận Ctrl hoạt động hay tóc đạt.

Bài `DDHairPreviewChecks.Run()` trước đây tắt chủ động cả hai cờ để tái hiện cache cũ. Nó hữu ích cho chẩn đoán GPU nhưng không đủ một mình để kết luận lỗi trên scene cũ thực tế hoặc Play Mode. Đối chứng `OfflineActualFlags/result.json` trong lượt này thay thế giới hạn đó cho đường Editor capture.

## Kiểm tra Play Mode thực tế

Phím/chuột được gửi qua **Windows SendInput vào đúng cửa sổ Unity art**, không gọi `Tick`, không gán progress hoặc queue sự kiện giả vào Input System. Recorder chỉ đọc **`ScreenCapture.CaptureScreenshotAsTexture` sau `WaitForEndOfFrame`**, lấy ảnh trước bước đo CPU; không gọi `SubmitRenderRequest`, `Camera.Render`, graph Evaluate hoặc thay bone. Diagnostic có vật liệu magenta tạm để đo pixel; video bàn giao dùng màu thật.

| Trường hợp | Kết quả |
|---|---|
| Đứng → crouch → giữ → đứng lên | PASS, progress 0 → 1 → 0 |
| Nhả Ctrl sớm và đảo chiều liên tục | PASS, ghi nhận progress trung gian, tóc giữ tương đối với Head |
| Đổi từng kiểu khi đứng | PASS, cả 4 lựa chọn xuất và 3 Raw study |
| Đổi từng kiểu giữa chuyển tiếp | PASS; frame đầu của tóc mới có progress **0,289–0,600**, không chỉ thử ở pose cuối |
| Đổi từng kiểu khi full crouch | PASS, cả 7 lựa chọn, đúng frame đầu sau đổi |
| Tắt/bật tóc tại full crouch | PASS, 0 rồi 1 lựa chọn active, không hiện pose cũ khi bật lại |
| Pause/resume giữa chuyển tiếp | PASS; tiến trình đứng yên ở **0,276031** trong diagnostic, rồi tiếp tục tới 1 |
| Đổi tóc khi đang pause | PASS, tóc mới cập nhật ngay tại progress đang giữ |
| Di chuyển khi crouch | PASS, tọa độ thay đổi trên sàn; không tạo crouch walk cycle mới |
| Đổi aim bằng chuột khi crouch | PASS, hai hướng aim được ghi nhận, không lệch tóc |

Một lựa chọn tóc active tại một thời điểm; lúc người dùng ẩn tóc thì không có lựa chọn nào active. Mọi renderer tham chiếu bone của **đúng character instance đang hiển thị**, gồm đúng Transform Head. Toàn bộ vertex tóc giữ tọa độ tương đối với Head, sai lệch tối đa **7,749×10⁻⁷ m (0,000775 mm)**. Root local Y=0, scale=1 và rotation cố định. Chênh pixel đo ở đỉnh là kiểm tra raster, không phải phép chứng minh mọi pixel bề mặt; đã xem thêm các frame màu thật. Không thấy trễ một frame rõ rệt, treo tóc hoặc nhảy vị trí trong mẫu đã ghi.

Các lượt ghi bị mất focus hoặc lỗi đọc file nhãn được giữ ở Unused và **không coi là lượt đầy đủ đạt**. Lỗi đọc file nhãn của observer đã sửa bằng đọc chia sẻ an toàn. Lượt dùng để kết luận là `fixed_final`; đối chứng cũ là `legacy_verified`; video màu thật là `beauty_final`. Observer không tham gia cập nhật tóc.

Viewer art bổ sung T ẩn/bật tóc, F8 pause, phím mũi tên di chuyển, RMB aim; Ctrl/H giữ đường điều khiển hiện có. Chỉ HUD thuộc camera đang xem được bật để tránh chữ của camera khác che tóc. Đây là sửa công cụ preview, không phải điều khiển player gameplay.

## Số đo trên instance Play Mode

Đơn vị m, mặt sàn Y=0; HIGH **đường tham chiếu**: tâm 1,60, bán kính 0,15, mép dưới 1,45. Đo mesh đang active trên cùng instance vừa render.

| Tóc | Đứng: đỉnh toàn bộ | Full crouch: đỉnh toàn bộ | Khoảng hở HIGH tham chiếu |
|---|---:|---:|---:|
| Tóc gốc CurrentHair | 2,000 | **1,430** | **+0,020** |
| Mohawk proxy đã hạ | 2,000 | 1,430 | +0,020 |
| Twin Buns proxy đã hạ | 2,000 | 1,430 | +0,020 |
| Curls proxy đã hạ | 2,000 | 1,430 | +0,020 |
| Raw Mohawk nguyên tỷ lệ | 2,179 | **1,609** | **−0,159** |
| Raw Twin Buns nguyên tỷ lệ | 2,150 | **1,580** | **−0,130** |
| Raw Curls nguyên tỷ lệ | 2,130 | **1,560** | **−0,110** |

Full crouch: Hips **0,070 m**, đỉnh thân/đầu **1,308640 m**, capsule **0,800 m**. Các Raw chỉ được thêm vào instance kiểm tra bằng cách đảo đúng hệ số fit đã ghi nhận của từng proxy, dùng cùng bind pose/bones; không thay FBX, tóc xuất hoặc thiết kế. Chúng không có collider và không lưu vào scene/model được duyệt.

**1,43 m và 0,02 m được xác nhận lại**, nhưng chỉ đúng tóc gốc/proxy đã hạ ở full crouch và đường HIGH tĩnh tham chiếu. Không áp dụng cho Raw nguyên tỷ lệ, không bảo đảm né HIGH đang rơi. Cosmetic không tham gia hitbox. Không thay collider, vật lý bóng, điều kiện hit/damage hoặc thêm miễn HIGH trong lượt này. Giới hạn silhouette cao hơn capsule 0,8 m vẫn còn như [báo cáo crouch v001](male-crouch-flow-v001.md).

## Bằng chứng và phạm vi

Art root:

- Video **`Previews/Review/Male_Hair_PlayMode_v003_Unity/Unity_PlayMode_Ctrl_Hair_Pause_Move_v003.mp4`**: normal Play Mode, HUD progress/tên tóc, đủ các thao tác. 960×540, 30 fps, 428 frame đã giải mã kiểm tra; thời gian nguồn **14,230 s**. Resample theo timestamp realtime, lặp frame đã render khi cần; không ép clock gameplay để giả real-time.
- `docs/Male_Hair_PlayMode_v003/playmode_audit.json`: số đo, case results, frame đầu sau đổi tóc, root/skeleton và đối chứng.
- `docs/Male_Hair_PlayMode_v003/{fixed_final,legacy_verified,beauty_final}/`: log từng frame, cờ ban đầu, input markers/events.
- `docs/Male_Hair_PlayMode_v003/OfflineActualFlags/`: ảnh đối chứng capture cũ/mới và số pixel.
- Raw frame và lượt không hoàn tất: `Previews/Unused/Male_Hair_PlayMode_v003/UnityFrames/`.
- Công cụ tái hiện: `UnityPreview/DD_Male_ExportTrial_v001/Tools/Male_Hair_PlayMode_v003/`.

**Preview v001 có lỗi hiển thị tóc, không dùng video đó để duyệt attachment.** Preview v002 trước là ảnh/video quay theo bước trực tiếp trong Editor, không phải bằng chứng đã bấm Ctrl Play Mode. Kết luận hiển thị tóc, thao tác input và số đo live trong báo cáo này thay thế phần tương ứng của hai báo cáo cũ; các số đo mesh CPU cũ không tự nhiên sai vì GPU lỗi, nhưng nay có phép đối chiếu live rõ ràng.

Các regression M1/M0d, serialization và hai peer NGO/UTP loopback đã báo trước kiểm tra progress, capsule, luật bóng/hit và network fixture; **không kiểm tra pixel tóc, skeleton binding hoặc hidden-renderer refresh**. Không dùng chúng làm bằng chứng tóc đạt, cũng không gọi lượt này là kiểm tra lại luật bóng/network.

**Chưa kiểm tra trên player gameplay chính**: player chính chưa gắn rig. Không suy từ preview sang tích hợp gameplay hoặc online đã đạt. Không thay model/weight/action, không thêm physics tóc, không thay số tam giác/xương export (default **89.608 / 20**); Raw trên instance chỉ phục vụ đo.
