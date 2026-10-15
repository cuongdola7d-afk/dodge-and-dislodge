# M4c: điều tra Editor.log gần 20 GiB — 13/10/2026

## File và bằng chứng

- Project thật: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`.
- File lớn: `Logs/Editor.log`; trước dọn: **21.300.806.171 byte (19,84 GiB)**.
- Đây là output của Editor PID7288, project thật (khởi động09/10), cùng các process con kế thừa handle. Windows Restart Manager xác nhận các handle; không chỉ dựa vào tên file.
- Log mặc định `%LOCALAPPDATA%\Unity\Editor\Editor.log` chỉ3684 byte khi kiểm tra. Validation log và `F:\Player.log` laptop là các file khác.
- Đọc các mẫu giới hạn đầu/giữa/cuối; không nạp21GB vào RAM. Đo file lớn trong5s: delta0 byte. Giữa các mẫu/file import có tăng27411 byte; lúc đóng Editor tăng thêm output shutdown. Không có phép đo tốc độ Play trước sửa có kiểm soát; không suy tốc độ quá khứ từ số đo idle.
- Giữ khoảng202KB bằng chứng ở `Logs/M4c-log-growth-evidence`: lỗi đầu tiên, stack, allocation dump đầu/giữa/cuối, số đo và biên nhận dọn. Không backup nguyên21GB.
- Người dùng đã lưu scene và đóng Editor/game. Sau khi PID7288 không còn và mở đọc độc quyền thành công mới xóa **đúng một file** bằng LiteralPath, không đệ quy. Thu hồi21.300.806.171 byte. Các log FAIL khác và validation clone được giữ.

## Nguồn phát sinh đã chứng minh

Khoảng1,01MB đầu file bắt đầu chuỗi:
1. UTP `RelayLayer.ReceiveJob.ProcessReceivedMessages`, nhánh `RelayMessageType.Rejected` (package đã cài, dòng255), gọi `Debug.LogError("Relay allocation maximum connected players limit reached.")`.
2. Stack native đi qua `DefaultBurstRuntimeLogCallback -> EditorMonoConsole::LogToConsoleImplementation -> PlayerLoopController::SetPaused -> EditorApplication.Internal_PauseStateChanged -> ProgressScope.ProgressBarPushScope`.
3. Exception: **ProgressBarPushScope can only be called from the main thread**, từ job Burst. Job abort để lại allocation của logging.
4. Engine lặp dump **TLS Allocator ALLOC_TEMP_TLS / ALLOC_TEMP_MAIN has unfreed allocations, size17213**. Mẫu2MB giữa file có310 cặp header; các địa chỉ và payload stack/chuỗi Relay lặp. Đầu dump chứa giờ23:19:11 (không đủ để gán ngày chính xác). Đây là nội dung chiếm phần lớn các mẫu giữa/cuối.

Đây là lỗi logging/lifecycle native do tự Error Pause trong đường log Burst; không phải20GB gameplay Debug.Log mỗi frame. Exception NullReference trong AllowsGameplay nằm trước sự cố ở code cũ; code hiện tại đã có guard null. 422 send-queue-full trong Player.log laptop không được coi là nguồn của dump này.

## Sửa

- `M0aEditorTransportSafety` tạm giữ **Error Pause tự động** trong Play của prototype trên Editor6000.6.5f1; chặn đường native pause sai luồng trước khi chạy transport. Thoát Play trả lại setting gốc, kể cả domain reload qua SessionState. Không đổi manual Pause, logger, mức log, stack trace hoặc package.
- Không tắt Debug.unityLogger và không lọc bỏ lỗi Relay đầu tiên. Windows không chứa nhánh Editor này.
- Snapshot MatchEnd giữ nguyên kết quả; ngừng heartbeat/RPC và revision heartbeat không còn cần thiết ở Finished, tránh tiếp tục gửi gameplay terminal.
- Collector chỉ lấy đầu/cuối8MiB cho log lớn hơn16MiB và đánh dấu file bounded; không ReadToEnd/sao chép toàn bộ20GB.
- Các allocation native đã hỏng trong process cũ cần đóng Editor để giải phóng; compile C# không sửa ngược allocator cũ.

## Kiểm tra và giới hạn

- Fixture offline trên Editor thực6000.6.5f1, scene M4c, một Burst job thực ghi lỗi: `Logs/M4c-log-native-fixture3.log` exit0. Lỗi đầu tiên hiện đúng một lần với stack; không ProgressBarPushScope, không ALLOC_TEMP_MAIN dump; Error Pause gốc được phục hồi khi thoát Play.
- Idle3,000s: +9539 byte (có output import/startup); Play6,000s với một lỗi Burst: +2748 byte, khoảng458B/s. File fixture cuối khoảng110KB, không vòng ghi vô hạn. Đây là Editor batch/offline, không GUI hay Cloud.
- Hai fixture trước được giữ: lần1 callback managed không thấy log native; lần2 đọc file active bằng API không cho sharing. Đã sửa fixture; không lấy chúng làm PASS.
- Full regression/build/Cloud scripted được ghi bổ sung dưới đây sau khi chạy. Không đồng nhất test scripted cùng máy với hai máy/mất mạng thật.
- GUI cần thử: mở M4c, tạo/join hai peer; disconnect6s, timeout20s, phòng mới. Kiểm tra Console vẫn có lỗi và mốc attempt/generation, không allocator dump; theo dõi kích thước log5–10s. Manual Pause vẫn hoạt động; Error Pause tự động được giữ riêng trong prototype và trả lại khi Stop Play.

## Networking còn tách riêng

Player.log laptop chứng minh membership HTTP10,03s và fresh DA join chỉ còn2,58s, hai SessionConflict và422 lỗi queue; **không có BIND**. Guard logging này không chứng minh nguyên nhân vì sao DA handshake laptop thất bại. Bằng chứng Editor có cùng room ID ở cuối file nhưng mẫu giới hạn chưa đủ dựng toàn bộ timeline hai máy. Chi tiết và các sửa membership có giới hạn ở [điều tra mạng](m4c-network-investigation.md).


## Kết quả cuối của bản giao

- Compile + full offline suite: `Logs/M4c-log-offline-final.log`, exit0; SDK lifecycle/identity guard, callback cũ, pause/deadline/ACK và regression M0a–M4c qua.
- Validate assets + Windows build: `Logs/M4c-log-build-final.log`, exit0. Đã giao368 file vào `Builds/M4cWindows`; hash từng file khớp nguồn build, biên nhận/manifest ở `Logs/M4c-log-delivery-receipt.json` và `M4c-log-build-manifest.json`. Smoke bản giao8s: scene M4c, không exception C#, không tự Auth/Join.
- Cloud scripted **Auth/MPS/NGO/DA thật cùng máy**, `Logs/M4cLogCloud-final`: hai peer exit0; failed network-start fixture → Join retry; TEST shutdown6s guest/authority → takeover, giữ snapshot, slot ACK, countdown3; timeout15s → service cleanup → phòng mới2/2 không restart.
- Thu mẫu file mỗi~1s trong105,25s: Editor572053 byte, Windows767434 byte; peak khoảng74,3KB/s và123,2KB/s (có output lỗi/stack của fixture). **0 allocator dump, 0 ProgressBarPushScope, 0 queue-full, 0 harness unpause, 0 HTTP429/UNCONFIRMED** trong attempt cuối. Các lỗi đầu tiên vẫn được ghi; không tắt logger.
- `Logs/M4cLogCloud` giữ FAIL429: fixture đã truy vấn GetJoined ngay sau cleanup dùng endpoint đó. Đổi fixture sang kiểm tra biên nhận service reconciliation trong đúng attempt, không thêm delay hoặc nới rate/queue/deadline. Cụm “BIND fixture” trong transcript là nhãn cũ của phép đổi endpoint sang loopback:1, không phải bằng chứng BIND lỗi ở mạng laptop.
- Collector đã thử với file tổng hợp17MiB: output đầu/cuối16MiB có nhãn bounded, marker đầu/cuối giữ, token giả được redact. Bypass execution policy chỉ ở process chạy test, không đổi policy hệ thống.
-1074 file C# package và6 baseline cấu hình/gameplay (manifest/lock/version, utility settings, pickup trace, M2 input) khớp hash trước sửa.
- GUI Editor/Windows, hai máy/Wi-Fi/hotspot và mất mạng thật **chưa kiểm chứng lượt này**. Cần thử lại và lấy log cả hai bên. Cloud cùng máy/fixture native không chứng minh nguyên nhân handshake laptop đã giải quyết.
