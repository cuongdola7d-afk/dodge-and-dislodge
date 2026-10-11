# M3 — ragdoll, rơi trở lại và đứng dậy

Project hiện tại: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`. Scene `Assets/Scenes/M3RagdollPrototype.unity`; Windows `Builds/M3Windows/DodgeDislodge.exe`. Unity6000.6.5f1, NGO2.13.3, MPS2.3.3 giữ nguyên. Snapshot đã thêm body và generation, nên cả hai tiến trình phải dùng bản M3 mới.

## Mở và thao tác — một người, một màn hình

1. Dừng Play cũ, đợi compile. **Dodge & Dislodge → M3 → Open ragdoll prototype**, hoặc mở scene M3 trong Assets/Scenes, Play; profile Editor `m0a_editor`.
2. Từ thư mục project, mở Windows profile khác:

   ```powershell
   & '.\Builds\M3Windows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name PlayerB
   ```

3. Create/join bằng mã; authority bấm Start round (3s prepare), chờ Playing. Bên HUD có quyền nhận tự WASD đến bóng, F trong1,2m và hạn15. Held có30 để ném. Giữ/thả trái=sệt, phải=bổng, đầy1s12–22m/s; R hủy.
4. Đặt cửa sổ đối thủ đứng vào đường ném trước, đổi sang người ném và thả cú ném trước khi đổi cửa sổ. Không phải điều khiển hai bên cùng lúc. Giữ đầy không tự ném; focus/menu/stance hủy theo M2.
5. Quan sát M3 BODY: HP, Playing/Ragdoll/Falling/GettingUp/Eliminated, protected, estimated return. M3 hồi body riêng, **không phải reconnect**. Menu Esc không tự pause trận.
6. M3 debug thu gọn để nhìn sân; mở khi cần xem slot/gen/hit event/impact speed/kick/phase remaining/safety. M2 vẫn có receiver/timer/shot/hits/HP. TEST end round hủy pending bodies; TEST next round ở M2 là hiệp mới chủ động. TEST restore HP không hồi sinh Eliminated trong cùng hiệp.

## Thông số và lựa chọn kỹ thuật

`Assets/M3/BodySettings.asset`: RagdollSeconds2,5; DropHeight4,5m; GetUpSeconds1,05; FallingGuardSeconds1,8; GetUpGuardSeconds1,5; KnockbackPerSpeed0,3; MaximumHorizontalKick8; UpwardKick2; UpwardPerSpeed0,06; JumpUpwardBonus2,5; Spin3; MaximumLinearSpeed12; MaximumAngularSpeed8; PhysicsStep1/120s; PublishSeconds0,05s.

Các lực là delta-v m/s cho cú hất ban đầu dựa vào vận tốc **tại contact**, gồm chuyển động trước hit, cap12; spin/cap angular dùng rad/s. Không thêm damage. Six-block rig với Rigidbody/joint thật; authority mô phỏng trong private physics scene chỉ chứa sàn/tường, reader kinematic hiển thị snapshot. Không đồng bộ bằng NetworkTransform body. Snapshot giữ cả6 bone pose/vel/angular vel để resume, cùng Auth/round/gen/phase/deadline/resources/kick/safety.

Xác bị xóa lúc body mới generation xuất hiện, không đợi dừng. Cơ thể mới rơi và có tiếp xúc PhysX sàn; get-up bằng khối có deadline. Guard chỉ đưa về center để hoàn tất, không tạo chuỗi mới. Collider/mesh M1 ẩn trong bảo vệ rồi bật tại center sau đứng dậy; NetworkObject identity/ownership giữ nguyên. Thả phím/chuột đang giữ rồi press mới sau trở lại; không replay input.

HP/stamina/cooldown/ball right và timer không reset do thay body. Stamina hồi/cooldown giảm bình thường theo gameplay thời gian; pause/countdown dừng. Giữ M2 một shot/lượt, pickup15/preparation30, wrong-side rolling→stop≤0,1→wait2, outside1; Free không player contact, wall damage, floor≤8 cutoff, bóng hit bật0,45/HP−1.

Dừng Play và tạo phòng mới khi chỉnh Inspector để chụp config. Không sửa Cloud/billing/package. Chưa M4/shrink/utilities/model/animation hoàn chỉnh hoặc hoạt ảnh chuyển bóng.

## Ca GUI cần thử

### A. Hit và chuỗi trở lại

- Cả hai chiều, low/high, quick/full12–22: hit đúng1HP và bóng bật ra. Người bị trúng khóa movement/F/charge/throw/dash; đối phương vẫn chơi và timer15/30 tiếp tục.
- Đứng/crouch/jump/di chuyển: hình học M1 vẫn đúng; high có thể qua crouch, low qua jump nếu không giao. Với một màn hình, thực hiện từng ca riêng; jump/moving khi đón bóng có thể cần cú ném dài sân và chuyển focus sau release.
- Còn HP: Ragdoll→xác mất ngay lúc Falling body mới xuất hiện→tiếp đất→GettingUp→Playing, khoảng4–5 giây gameplay. Fast hit hất mạnh hơn slow, jump có lực lên; không rung/nổ. Mỗi hit một event, generation chỉ tăng ở hit và replacement.
- Giữ phím/chuột trong chuỗi: không action muộn khi trở lại; thả rồi nhấn mới. Stamina/cooldown tiến triển bình thường, không refill/reset tức thì.

### B. Bảo vệ, HP0 và an toàn

- Trong Ragdoll/Falling/GettingUp, bóng tấn công đi xuyên không HP/không tiêu damage/không deflection vì protected body. Normal loop một bóng khó tạo shot thứ hai kịp; dùng fixture/TEST nếu cần, ghi rõ loại bằng chứng. Khi Playing lại, hit được ngay, không grace miễn sát thương.
- Lặp hit đếnHP0: Eliminated vẫn có ragdoll, chờ hơn5s không replacement/F/input. TEST restore HP không tự hồi sinh; chỉ TEST next round chủ động mới trở lại. Không nhầm TEST round với luật M4 tự kết thúc.
- Xác/bộ khối rơi không cản đối thủ hoặc bóng, không đẩy Free. Thử đứng gần xác và Free đang lăn; người vẫn không đẩy Free theo M2.
- Hit mạnh/jump đưa xác ngoài sân: nếuHP>0 vẫn replacement tại center đúng slot. Tiếp đất không HP−1. Khi guard dùng safe recovery, HUD/log ghi reason/count; HP/event/generation không tăng do guard.

### C. Pause/takeover/reconnect từng pha

- Mở Esc sẵn sau release. Khi Ragdoll, TEST disconnect+auto retry6s ở **guest**, rồi làm ca khác ở **writer**. Sau phục hồi đúng Auth/slot, cùngHP/gen/bone velocities/phase remaining, countdown3; chỉ chạy phần còn lại, không ragdoll2,5 lại.
- Lặp lúc Falling và GettingUp. Các cửa sổ này khoảng1s, nên chuẩn bị thao tác trước; nútTEST chỉ mô phỏng shutdown, không chứng minh mất mạng thật.
- Ngắt lại trong countdown: cơ thể đứng yên, timers/resources không chạy; không body trùng hoặc trả control sớm.
- Hủy recovery/timeout/Leave hoặc TEST end round khi pending: không callback cũ xuất hiện body hoặc control ở phòng/hiệp cũ. Phòng mới sạch HP/bodies/timers.
- Waiting creator đóng phòng vẫn đưa guest menu; Playing Leave xác nhận forfeit; code cũ/third peer/fullroom giữ regression.

### D. Regression M1/M2

- GUI input Editor sau thu gọn/expand panel: press đầu, giữ đầy, release một shot; UI click/hold không charge/throw, R/menu/focus/stance cancel không ném muộn.
- Hạn pickup15 đúng receiver; invalidF/menu/rolling không reset; F→prepare30; timeout15/30 chuyển đúng một lần. Free wrong side còn lăn chưa chuyển, stop+2; outside1 không chờ2; no Free8.
- Walk/sprint/crouch/jump/dash không đẩy Free; walls giữ damage, floor speed≤8 mới spent; takeover giữ mọi timer bóng.
- Ném và thao tác bình thường sau body-return/recovery không cần restart, chỉ một controller của mình.

## Phân loại bằng chứng

Người dùng xác nhận GUI **M2 trước M3** đạt luật một-shot/30/15/stop+2/no-push/hit bounce1HP. M0c TEST GUI trước đây đã được người dùng thử; không chứng minh M3 mới hoặc mất mạng/kill/hai máy khác mạng.

Offline pure và native PhysX trong Play mode kiểm tra code/physics; hai peer NGO/UTP loopback dùng Auth/Lobby fixture, injected disconnect/election, scripted RPC/input. Đây không phải Unity Cloud election/reconnect thật hoặc mouse GUI. Cloud scripted (nếu chạy) cũng không được coi là giữ/thả GUI thật.

M3 chưa prediction/lag compensation; reader dùng pose snapshot20Hz, joint solver takeover không bảo đảm từng-bit mọi máy. DA chỉ giữ checkpoint đã publish; trạng thái local chưa flush khi crash không được bảo đảm. Chưa kiểm chứng mất mạng thật, kill tiến trình, hai máy/hai mạng. Không kết luận DA đáp ứng gameplay cạnh tranh từ offline.


Request F/throw mang cả body generation và input generation; input generation đổi khi hit/trả điều khiển/kết thúc. Request gửi trong bảo vệ không được chấp nhận muộn sau khi Playing, ngay cả khi room/epoch/ball token còn hợp lệ. Tiếp đất lấy callback va chạm PhysX với sàn riêng; không suy ra từ độ cao. Camera M3 dùng FramingHeight9 để thấy cơ thể đang rơi.

## Kết quả triển khai M3 ban đầu — 11/10/2026 (trước sửa reconnect)

| Nhóm | Kết quả và giới hạn |
| --- | --- |
| Compile / assets | PASS trên Unity6000.6.5f1, validate M0a–M3; source và asset M3 trong project gốc khớp bản đã kiểm tra/build. |
| Native PhysX offline | PASS 8 ca hai slot × đứng/crouch/jump/di chuyển; hit quét22m/s đúng1HP/event, bóng bật, bảo vệ xuyên bóng, force cap; cả8 return4,558s, Safety=None. Kiểm tra so lực12/22, HP0 không replacement, safe guard, resources, wire snapshot, pause/reload và stale input/terminal. |
| NGO/UTP loopback offline | PASS RPC nhặt/ném thật, HP/phases đồng bộ, native collider tắt/bật đúng, chỉ2 player identity; injected takeover ở Ragdoll/Falling/GettingUp, snapshot trước ACK, countdown giữ pose/vel/resources/deadline; request F cũ bị từ chối sau Playing, F mới được chấp nhận. Auth/Lobby và election là fixture, không chứng minh Cloud reconnect. |
| Regression | PASS các suite M0a/M0b/M0c/M0d/M1/M2: room lifecycle/snapshot/recovery, geometry/movement, charge/UI rect và luật bóng15/30/2/1, no-push, swept hit/bounce. Input là scripted, không mouse GUI. |
| Cloud thật, scripted | PASS Editor batch profile `m3_probe_editor` + Windows `m3_probe_windows`, cùng máy qua MPS/Auth/DA thật. Một cú sệt22m/s Windows→Editor: cùngHP2, shot1/event1, Ragdoll gen2→Falling/GettingUp/Playing gen3, return4,554s gameplay, không bảo vệ sau return, mỗi peer2 player identities. Hai bên Leave/cleanup hoàn tất. Không injected latency; chưa đo RTT. |
| Windows | Development build PASS, 367 file đã copy và kiểm hash; exe tại `Builds/M3Windows/DodgeDislodge.exe`. Startup bản giao chạy8s không runtime exception rồi dừng smoke có kiểm soát. Đây không phải ca kill/reconnect. |
| GUI M3 / Cloud recovery | **Chưa thử** mouse/keyboard GUI M3, cú bổng hoặc ném Editor→Windows trên Cloud, takeover/reconnect Cloud từng pha. Làm các nhóm A–D ở trên. |
| Các giới hạn giữ nguyên | Chưa mất mạng thật, kill tiến trình, hai máy/hai mạng hoặc đánh giá latency/lag compensation. Không suy ra từ TEST hay fixture. |

Bằng chứng tại `Logs/M3-final.log`, `Logs/M3-build.log`, `Logs/M3-startup.log`, `Logs/M3Cloud/Editor.log`, `Logs/M3Cloud/Windows.log`, `Logs/M3Cloud/host.txt`, `Logs/M3Cloud/guest.txt` và `Logs/M3-evidence.json`. Các mốc realtime của hai process có gốc khác nhau; không trừ chúng để gọi là RTT.

Cloud probe chỉ chạy khi có flag `-dd-m3-probe` trong development/Editor; GUI bình thường không tự tạo/join. Dùng các profile probe riêng, không thay profile người dùng. 29 file Packages/ProjectSettings đã đối chiếu hash không đổi; không Git/Cloud/billing. Bản sao kiểm tra tại `F:\Dodge&Dislodge\_M3Validation` được giữ lại. Automatic approval review từ chối xóa đệ quy vì chưa xác nhận nội dung được phép xóa; project/build giao không bị ảnh hưởng. Cloud cleanup có một cảnh báo MPS StopAsync “session was never started”; cả hai tác vụ Leave/cleanup hoàn tất và hai process thoát0. Không dùng cảnh báo này để tuyên bố Cloud recovery đã đạt.

## Sửa reconnect Cloud M3 — 11/10/2026

### Nguyên nhân từ log người dùng và API NGO2.13.3

Bằng chứng gốc giữ ở `Logs/M3Reconnect-before/user-Windows.log` và `user-Editor-timeline.txt`. Editor log gốc rất lớn do dump allocation; chỉ trích các mốc liên quan, không sao chép hoặc xóa toàn bộ log.

Stack Windows: `ConnectionApprovedMessage.Handle → NetworkSceneManager.SynchronizeNetworkObjects:2065 → AddSceneToClientSynchronization → SceneHashFromNameOrPath:790`. Đây là lỗi **tính hash khi xây danh sách scene đồng bộ**, trước khi gửi scene synchronization; không phải gameplay chủ động gọi LoadSceneAsync với tên rỗng. NGO lặp tất cả scene Unity đang loaded và truyền `scene.path` cho hàm hash.

M3PhysicsRig tạo scene `M3 private body <slot> <guid>` bằng CreateScene để tách PhysX. Scene này có name nhưng **path rỗng, buildIndex−1**, không phải asset trong build list. Các khối/xác không có NetworkObject; dù vậy scene vẫn bị NGO thu vào danh sách khi late join/reconnect. Windows đã takeover và còn rig được bảo vệ nên gặp nhánh này. Scene gameplay Windows vẫn là `Assets/Scenes/M3RagdollPrototype.unity`, được BuildWindows đưa vào build rõ ràng. Thêm scene runtime vào build không giải quyết được path rỗng.

Exception bị NetworkMessageManager bắt và ghi console, nhưng bước synchronize bị bỏ dở; peer trở lại được cấp client3 mà Editor vẫn connected=False, objects=0. Vì vậy chưa có player/MatchState/body để RestoreBeforeAck. Không có bằng chứng lỗi HP hoặc body ACK là lỗi đầu tiên. Editor tiếp tục chạy tới terminal từ Update; log không cho thấy exception scene này phát sinh ở Editor. Nếu bật Error Pause và có exception khác, watchdog hiện có vẫn chỉ retire recovery theo realtime; không tự bỏ pause của người dùng.

[Hướng dẫn Unity về runtime scenes và VerifySceneBeforeLoading](https://docs-multiplayer.unity3d.com/netcode/2.3.2/basics/scenemanagement/using-networkscenemanager/) phù hợp với API installed: ValidateSceneBeforeLoading chạy trước AddSceneToClientSynchronization và SceneHashFromNameOrPath.

### Timeline ca người dùng gần nhất, phòng 2Jbps…

| Bước | Bằng chứng |
| --- | --- |
| Editor bắt đầu TEST giữa ragdoll | UTC18:55:04,207; now57,550, deadline72,550; heldRevision1371, epoch0, NGOclient1/3objects. |
| Shutdown / giữ membership | Xong18:55:04,230; same session/lobby ID, member=True, networkStopped, NGO0objects. |
| Windows takeover / pause | Windows Reconnecting epoch1, now59,313, deadline74,312, frozenRevision1406. Đây là deadline của bên phát hiện trên timeline của nó; không trừ đồng hồ process để suy ra RTT. |
| Retry sau6s | Editor18:55:10,210; now63,554, còn9s. |
| Membership API | Xong18:55:10,572; member=True; same lobby/session. |
| Chờ Relay binding cũ | Xong18:55:14,731; now68,074, còn4,48s. Giữ cơ chế quiet-time hiện có, không tăng hạn recovery. |
| DA join mới | Bắt đầu18:55:14,732; retained Lobby, member=True, networkStarting. |
| Scene sync thất bại ở Windows | Stack hash('') kể trên khi xử lý ConnectionApprovedMessage. Log exception không có UTC riêng; nằm sau pause và trước timeout. Không có snapshot/slot ACK/countdown thành công. |
| Editor hết hạn |18:55:19,211; now72,554≥deadline72,550; NGOclient3 nhưng connected=False, objects0. Retire attempt, không đoán winner. |
| Windows kết thúc | now74,313≥deadline74,312; Finished/ReconnectTimeout, winner slot1 theo authority. |

### Thay đổi

- M3NetworkScenes được gắn trên NetworkManager và cài callback public VerifySceneBeforeLoading mỗi OnClientStarted/OnServerStarted, kể cả reconnect. Chỉ scene có prefix riêng của M3 bị loại **trước hash**; scene gameplay và validation khác được giữ. VerifySceneBeforeUnloading cũng giữ scene vật lý cục bộ để NGO không xóa rig dùng phục hồi.
- Callback được gỡ khỏi SceneManager cũ khi manager mới xuất hiện hoặc component bị hủy. Không sửa package, không dùng API nội bộ để xóa queue hoặc ép synchronization complete.
- Log ngắn scene synchronize/synchronize complete và scene bị loại có name/path/index. Các player NetworkObject giữ scene gameplay/ownership; rig cục bộ được dựng bằng MatchState snapshot.
- Giữ snapshot revision/identity, restore collider/controller và toàn bộ rig generation/pose/linear-angular velocity/progress trước ACK. Không bỏ ACK, không tăng reconnect15s hoặc countdown3s.
- LocalStopped chặn ghi state, bóng, body simulation và ACK sau timeout/Leave. Cached view chuyển terminal, giữ HP/event và mốc đồng hồ đã đóng băng; dọn rig. Không giả lập kết quả authority khi không nhận được kết quả. Observe không nhận snapshot Playing đến muộn để ghi đè view terminal.
- MatchEnd không dựng rig hoặc trả control từ snapshot cũ. Getter/view terminal chỉ có hiệu lực một lần; phòng mới Bind một lifetime khác, giữ hàng rào room/generation/epoch hiện có.

### Các ca GUI cần thử lại trên build mới

1. Cả hai mở scene/bản M3 mới. Create/join, Start round; Windows ném để Editor authority bị hit. Mở Esc sẵn; giữa Ragdoll bấm **TEST disconnect NGO + auto-retry6s**. Mong đợi pause, đúngHP2/gen2/phase và pose-vận tốc snapshot, ACK rồi countdown3; resume chạy phần còn lại, không ragdoll lại2,5s.
2. Lặp giữa Falling và Getting Up; chụp gen3/progress trước ngắt. Sau resume không xuất hiện xác/body thứ hai, không trả control trong protected phase.
3. Đổi bên bị ngắt (guest), rồi đảo creator Editor/Windows để authority Windows cũng reconnect. Thử ngắt lại trong countdown.
4. TEST hold20s để timeout; cả hai Leave rồi tạo phòng mới, chờ hơn8s. HUD không tiếp tục Returning của phòng cũ; HP3, không body/ACK/callback cũ.
5. Đây vẫn là TEST shutdown với internet hoạt động. Mất mạng thật, kill và hai máy/hai mạng chưa được coi là đạt.

### Bổ sung từ lần tái hiện Cloud trong lượt sửa này

Ca Cloud đầu tiên chưa có checkpoint hit ở peer sống sót: ngắt ngay cùng frame hit, trước publish. Ca thứ hai hỏng vì file đồng bộ của probe bị sharing violation; đã sửa ghi file nguyên tử. Các ca này không được tính PASS recovery.

Sau khi chờ peer thật nhận hit/gen, Cloud đã đi qua scene synchronization và nhận checkpoint, nhưng probe phát hiện collider M1 của player proxy vừa spawn còn bật tới LateUpdate. Cleanup của probe tạo VoluntaryLeave; đây không phải bằng chứng hết hạn 15s sớm. Không có bằng chứng đồng hồ nhảy là nguyên nhân của ca đó.

Bản sửa áp dụng protected/terminal ngay trong OnNetworkSpawn/OnValueChanged của M1 và RestoreBeforeAck cho cả player proxy, không chỉ local owner. Trình bày body Playing mới dùng motion của generation hiện hành cho tới khi owner publish motion mới. Không bỏ kiểm tra body/snapshot/ACK.

Authority mới kiểm tra tập ConnectedClients thực tế khi đang Running/Armed: peer đã rời NGO thì pause ngay, không đợi thêm lease heartbeat. Đổi owner khi cả hai peer vẫn kết nối không gây pause. Body có LastGameplayClock riêng được serialize; pause chỉ rebase anchor này, giữ nguyên phase cursor/deadline/bone pose/vel/resources. Resume không mô phỏng bù khoảng chờ election hoặc pause. M3RegressionChecks kiểm tra round-trip và remaining không đổi. Deadline local pending dùng realtime và không nhận mẫu NGO clock mới trước handshake; đây là hardening có kiểm tra offline, không phải kết luận đã quan sát clock jump trong log.

Các thử Cloud dưới đây dùng Editor batch + Windows development, Authentication profile riêng, MPS/DA thật, TEST shutdown + retry6s, internet còn hoạt động, không latency injection. Probe đợi peer nhận checkpoint hit bằng luồng mạng thật trước TEST; không inject snapshot/body/ACK/election. Quyết định sát thương, nhặt/ném, scene sync, takeover và phục hồi vẫn dùng code production. File evidence chỉ phối hợp kiểm tra. Chưa đo RTT; độ trễ từng bước recovery không được gọi là RTT. Không coi các ca này là GUI giữ/thả chuột, mất mạng thật, kill hoặc hai máy/hai mạng.

### Timeline Cloud đạt: Editor authority, Ragdoll, phòng hkACue…

Bằng chứng: thư mục `Logs/M3ReconnectCloud-host-Ragdoll-fixed-1791661034229`. Thời gian UTC10/10/2026 tương ứng sáng11/10 tại Việt Nam.

| Bước | Mốc thực tế |
| --- | --- |
| Checkpoint hit đã tới cả hai peer | Editor19:37:47,674 và Windows19:37:47,745: HP2, gen2, event1. |
| TEST disconnect Editor |19:37:47,747; trace begin now15,257, local deadline30,255 (15s tại lúc tạo deadline). |
| Windows takeover/pause |19:37:47,843; shared deadline30,346, epoch1; frozen Ragdoll/gen2, còn2,461s pha. Không đợi thêm2s lease sau xác nhận NGO peer đã rời. |
| Retry/membership |19:37:53,755 bắt đầu; hoàn tất54,013, member=True, session/lobby giữ cùng ID. |
| Relay quiet / DA join |19:37:58,293 / 58,297; local deadline vẫn30,255, còn4,45s. |
| Scene synchronization |19:38:00,778 Synchronize; 00,793 SynchronizeComplete và NGO connected client3, objects3. Windows log loại `M3 private body 0…`, path='', index−1 trước hash; không còn exception Scene ''. |
| Player/body/snapshot | Editor19:38:00,799 có2 player và frozen revision54+; RestorePose/RestoreBeforeAck đã dựng rig gen2, tắt native collider, kiểm tra đầy đủ body snapshot. |
| ACK/countdown | Windows19:38:00,869; Editor thấy ACK00,940. Shared deadline vẫn30,346, epoch1; resumeAt31,378=3s sau bắt đầu countdown. ACK trước local expiry khoảng1,8s. |
| SDK API hoàn tất |19:38:01,264; nhận snapshot55, slot0/client3/ACK1. Callback NGO/snapshot có thể tới trước API await hoàn tất; guard vẫn giữ. |
| Resume / hoàn tất body | Windows19:38:03,875, Editor03,942: Running. Body tiếp tục đúng phần còn lại; Playing khoảng08,38–08,47, HP2/event1/gen3, hai player. Cả hai PASS và cleanup. |

`SceneEvent.SceneName` rỗng trong event Synchronize/Complete là metadata event mặc định; không phải yêu cầu LoadSceneAsync('') hoặc asset path. Việc loại scene PhysX trước hash và SynchronizeComplete/NGO connected mới là bằng chứng nhánh lỗi đã được xử lý.

Các ca guest đầu tiên của batch kiểm tra bên nhận sau khi authority đã ném, nên probe báo “controlled initial allocation” dù transfer hợp lệ. Chưa ngắt ở các ca đó. Probe nay kiểm tra FirstSide không đổi, rồi chạy lại; không sửa luật lượt bóng để chiều theo probe.

### Kết quả lượt sửa reconnect đã chạy — 11/10/2026

- Compile/validate assets PASS và full regression M0a–M3 PASS: `Logs/M3-reconnect-complete-checks.log`. Gồm 8 PhysX native slot/stance, wire snapshot, pause/clock anchor/terminal guard và ba handoff NGO loopback với body-aware ACK. Loopback/injected election là offline.
- Build Windows cuối PASS: `Logs/M3-reconnect-midphase-build.log`. Thay đổi cuối sau full suite chỉ là tùy chọn probe chờ phase age, không đổi gameplay; đã compile/validate và thử Cloud với tùy chọn đó. 367 file giao tại `Builds/M3Windows` đã so SHA256 với build kiểm tra. Startup bản giao chạy8s không C# runtime exception; có cảnh báo Curl35 connection reset. Probe startup được dừng có kiểm soát, không phải ca kill/reconnect.
- **Cloud thật scripted: 13 ca PASS ở cả hai process = 11 reconnect + 2 timeout/phòng mới.** Editor batch + Windows qua MPS/Auth/DA, cùng một máy, internet hoạt động. Không inject takeover, snapshot hoặc ACK. Countdown giữ3s, reconnect giữ15s; thời gian từ TEST đến quan sát countdown là12,970–13,593s, gồm hold6s và chờ Relay binding. Đây không phải RTT.
- Các ca khẳng định Auth/slot/room không đổi; HP2/event1, generation2 hoặc3 đúng pha; snapshot đầy đủ body/config/resources/pose và linear-angular velocity không đổi trong pause/countdown; rig đúng generation, native collider tắt khi protected, chỉ2 player identity; sau resume tới Playing/gen3 không lặp hit hoặc chuỗi replacement.
- Hai timeout dùng **TEST hold20s**, dừng trong15s; survivor ghi ReconnectTimeout đúng winner, local peer terminal không đoán kết quả chưa nhận; không countdown/resume. Cả hai Leave rồi vào room ID mới, Playing/HP3/event0, quan sát8s không có body/result cũ. Không ép Cloud trả scene-load completion muộn trong các ca này; guard late HTTP/NGO completion được kiểm tra riêng offline.
- Sáu lần failed đã được giữ log: checkpoint hit chưa publish, race file probe, proxy collider trước bản sửa, và ba assertion phân bóng sai trong probe. Không đưa vào13 PASS.

Bảng dưới lấy trực tiếp từ `Logs/M3-reconnect-evidence.json`; “pha còn lại” là thời gian body trong checkpoint authority đã đóng băng, không phải đồng hồ process. Khi Windows là host, `host.txt` thuộc Windows và `guest.txt` thuộc Editor.

| Authority before disconnect | Disconnected peer | Case | Frozen gen / phase remaining | TEST to countdown | Evidence in Logs |
| --- | --- | --- | --- | --- | --- |
| Editor | Editor | Ragdoll / reconnect | 2 / 2.461s | 13.193s | PASS / `M3ReconnectCloud-host-Ragdoll-fixed-1791661034229` |
| Editor | Editor | Falling / reconnect | 3 / 1.720s | 13.100s | PASS / `M3ReconnectCloud-host-Falling-reconnect-1791661100354` |
| Editor | Editor | GettingUp / reconnect | 3 / 0.966s | 12.999s | PASS / `M3ReconnectCloud-host-GettingUp-reconnect-1791661100354` |
| Editor | Editor | Ragdoll / timeout/new room | 2 / 2.485s | - | PASS / `M3ReconnectCloud-host-Ragdoll-timeout-newroom-1791661100354` |
| Editor | Windows | Ragdoll / reconnect | 2 / 2.363s | 12.990s | PASS / `M3ReconnectCloud-Editor-authority-guest-Ragdoll-reconnect-1791661597578` |
| Editor | Windows | Falling / reconnect | 3 / 1.604s | 13.138s | PASS / `M3ReconnectCloud-Editor-authority-guest-Falling-reconnect-1791661597578` |
| Editor | Windows | GettingUp / reconnect | 3 / 0.949s | 12.970s | PASS / `M3ReconnectCloud-Editor-authority-guest-GettingUp-reconnect-1791661597578` |
| Editor | Windows | Ragdoll / timeout/new room | 2 / 2.362s | - | PASS / `M3ReconnectCloud-Editor-authority-guest-Ragdoll-timeout-newroom-1791661597578` |
| Windows | Windows | Ragdoll / reconnect | 2 / 2.500s | 13.051s | PASS / `M3ReconnectCloud-Windows-authority-host-Ragdoll-reconnect-1791661597578` |
| Windows | Windows | Falling / reconnect | 3 / 1.773s | 13.054s | PASS / `M3ReconnectCloud-Windows-authority-host-Falling-reconnect-1791661597578` |
| Windows | Windows | GettingUp / reconnect | 3 / 0.966s | 13.592s | PASS / `M3ReconnectCloud-Windows-authority-host-GettingUp-reconnect-1791661597578` |
| Editor | Editor | Ragdoll / reconnect (age >=0.6s) | 2 / 1.827s | 13.593s | PASS / `M3ReconnectCloud-mid-Editor-authority-Ragdoll-1791662142388` |
| Windows | Editor | Ragdoll / reconnect (age >=0.6s) | 2 / 1.763s | 13.579s | PASS / `M3ReconnectCloud-mid-Editor-guest-Ragdoll-1791662142388` |

Bằng chứng từng ca gồm Editor.log, Windows.log, host.txt, guest.txt và frozen.bin trong thư mục Logs ghi ở bảng. `Logs/M3-reconnect-evidence.json` lưu timeline, SHA source/scene/assembly và giới hạn; `Logs/M3-reconnect-build-manifest.json` lưu hash367 file. 130 source/meta/config liên quan khớp bản sao kiểm tra; 29 file Packages/ProjectSettings không đổi. Các asset global do Unity tự serialize ở bản sao không được copy ngược để ghi đè project. Không Git/package/Cloud/billing; giữ nguyên bản sao `F:\Dodge&Dislodge\_M3Validation`.

**Còn cần người dùng thử GUI trên bản này:** dừng Play/bản Windows cũ, đợi Editor compile, mở M3RagdollPrototype và Windows profile riêng theo phần đầu. Dùng một màn hình: đặt đối phương vào đường bắn trước, ném xong mở Esc sẵn; bấm TEST retry6s khi HUD Ragdoll còn khoảng1,9s. Kiểm tra HP/gen/protected/phase remaining, pause→countdown3→tiếp phần còn lại. Lặp Falling và Getting Up, đảo creator/guest; thử ngắt lại trong countdown, hủy recovery hoặc timeout rồi room mới. Không dùng nút TEST ném thay bằng chứng giữ/thả chuột; thử charge/movement/F sau return để regression input.

Editor guest với Windows authority đã thử Ragdoll giữa pha; Falling/GettingUp của tổ hợp này chưa có ca riêng. Ba pha của Editor authority, Windows guest và Windows authority đã có bằng chứng trong bảng. GUI thật, ngắt lại trong countdown trên M3 mới, mất mạng thật, kill tiến trình, hai máy/hai mạng và completion scene Cloud cố tình tới muộn vẫn chưa được chứng minh. DA chỉ giữ checkpoint đã publish; không khẳng định phục hồi tick chưa publish khi crash. Không suy ra khả năng gameplay cạnh tranh hoặc độ trễ mạng từ các kết quả này.

## Sửa ragdoll visuals giữa Editor và Windows — 11/10/2026

### Nguyên nhân đã xác nhận bằng renderer và ảnh

Log người dùng lần này thực sự chạy `Builds/M3Windows`; đây không phải lần mở nhầm M2 trước đó. Windows nhận HP/phase và đủ sáu bone pose, nhưng peer đọc không mô phỏng private PhysX scene. `M3PhysicsRig.Load` chỉ ghi `Rigidbody.position/rotation`; Unity chờ bước mô phỏng để publish sang Transform. Sáu cube tồn tại, renderer bật, parent có scale identity, layer0 và nằm trong camera mask, nhưng cả sáu mesh vẫn tại world origin. Chúng chồng thành một khối ở vạch giữa. Authority có gọi Simulate nên nhìn đúng; ownership của capsule không quyết định việc render ragdoll.

Tái hiện bằng Windows D3D11 thật với fixture reader không Simulate: `Logs/M3VisualRender-before-Windows/Windows-before-slot1-Ragdoll.png` thấy đúng khối cam tại vạch giữa. JSON cạnh ảnh ghi torso Rigidbody x=4,169/y=0,272/z=0,582, nhưng Transform=(0,0,0); sáu transform đều sai. Các fixture hai slot, Ragdoll/Falling/GettingUp có sai lệch tối đa7,887m. Sáu renderer “visible” hoặc HP/phase khớp không chứng minh sáu phần cơ thể được đặt đúng.

Đã đối chiếu tài liệu và API Unity6000.6.5f1 đang cài: [Rigidbody.position](https://docs.unity3d.com/cn/6000.0/ScriptReference/Rigidbody-position.html), [Rigidbody.PublishTransform](https://docs.unity3d.com/cn/6000.0/ScriptReference/Rigidbody.PublishTransform.html). Không sửa prefab hay thêm scene vào build để che lỗi pose.

### Thay đổi

- Load snapshot gọi `PublishTransform()` cho **cả sáu Rigidbody**, áp dụng world position/rotation ngay cho mesh. Các phần là siblings dưới root identity, không có child-render transform bị bỏ sót. Reader vẫn kinematic và không Simulate.
- Khởi tạo, cập nhật reader, Getting Up, pause, takeover và restore trước ACK cùng dùng đường publish đó. Không tự suy ra pose từ marker, không đưa cơ thể về origin.
- Dispose tắt từng renderer ngay rồi tắt root, trước Destroy/UnloadSceneAsync. Đổi generation bỏ hình xác cũ ngay khi body Falling mới xuất hiện.
- RestoreBeforeAck yêu cầu sáu renderer active, đúng generation, world pose/rotation/scale theo snapshot; không chỉ kiểm tra rig tồn tại. Giữ kiểm tra identity/body/collider/snapshot/ACK và deadline15/countdown3.
- Body vẫn ở private physics scene không có NetworkObject/input; không va chạm capsule/bóng trong gameplay scene. Authority giữ HP/phase/timer/ball; không thêm damage hoặc hồi tài nguyên. Không đổi thông số ragdoll/knockback.
- Probe ảnh chỉ chạy khi truyền `-dd-m3-visual-evidence`. Native Editor Game view và Windows được chụp bằng ScreenCapture sau WaitForEndOfFrame; JSON ghi Auth/slot/generation, shared revision, body clock, bone world poses, renderer/camera và số khối active của slot. Không tự mở phòng khi chạy game bình thường.
- Nhãn phòng mới là **M3 r2 / Ragdoll / visual r2**, giữ tên scene sau khi NetworkManager chuyển sang DontDestroyOnLoad. HUD tách Game ready/NGO/Lobby từ phần sửa trước; frozen motion giữ epoch cũ trong countdown, readiness dùng ACK epoch hiện tại thay vì coi frozen pose là chưa nhận snapshot.

### Phân loại bằng chứng

Các kiểm tra Cloud dùng Authentication/MPS/NGO/DA thật trên cùng một máy. Nhặt/ném và TEST retry được scripted qua API production; **không phải người kiểm thử giữ/thả chuột bằng GUI**. Phần hình ảnh là frame Game view/Windows thật có HUD, đã được mở và quan sát; không dùng headless HP/phase PASS thay cho renderer.

Các lượt camera-request trung gian giữ nguyên dưới `Logs/M3VisualCloud-*`. Ảnh chụp trong quá trình publish/culling có thể chứa draw data của frame trước, nên không dùng chúng để kết luận xác cũ đã biến mất. Bằng chứng chính là các thư mục `M3VisualGUI-*`, chụp frame đã render hoàn chỉnh, kiểm tra đúng6 phần active cho slot và không có xác cũ trong ảnh Falling. Hai peer chụp ở thời điểm khác nhau; pose mỗi frame được đối chiếu với snapshot riêng cùng revision/clock, không coi hai ảnh bất kỳ là cùng tick.

Một lần gọi M3RegressionChecks trực tiếp ngoài Play bị từ chối CreateScene; log `M3-visual-r2-native-regressions.log` được giữ và không tính PASS. Regression private PhysX phải chạy qua Play-mode harness. Fixture và NGO loopback là offline, không phải Cloud reconnect.

### GUI người dùng cần thử lại — một màn hình

1. Dừng Play/bản Windows cũ, đợi Editor compile. Mở **M3RagdollPrototype**. Chạy đúng `Builds/M3Windows/DodgeDislodge.exe -dd-profile m0a_windows -dd-name PlayerB`; kiểm tra nhãn **M3 r2** ở cả hai. Thu gọn panel, phóng Game view khi cần nhìn rõ.
2. Editor create, Windows join. Start round; dùng F/giữ-thả chuột thật. Đặt mục tiêu trước, đổi cửa sổ người ném để bắn. PlayerA bị hit: cả hai thấy sáu khối xanh tại chỗ hit rồi văng, không có khối ở vạch giữa. Lặp PlayerB: Windows phải thấy đủ cơ thể cam local.
3. Quan sát đổi generation: xác cũ biến mất, chỉ body mới Falling ở tâm an toàn của đúng slot; rơi, Getting Up rồi capsule điều khiển xuất hiện. Không thấy hai cơ thể, không trả điều khiển/collider khi Protected.
4. TEST retry6s giữa Ragdoll, Falling và Getting Up; đảo creator/guest. Cả hai thấy cơ thể giữ pose trong pause/countdown3 và tiếp tục đúng tiến trình. Thử ngắt lại trong countdown, hủy recovery/timeout rồi phòng mới để regression callback cũ.
5. Thử hit khi mục tiêu di chuyển/crouch/jump; một hit đúng1HP, bóng bật rồi tự do; body protected/ragdoll không đẩy bóng. Thử F/charge/movement sau trở lại để kiểm tra input Editor thật.

Chưa coi mất mạng thật, kill tiến trình hoặc hai máy/hai mạng là đã đạt. Không đo RTT/không latency injection trong lượt này; không suy ra chất lượng đường bay/joints hoặc độ trễ cạnh tranh từ các ảnh/scripted test. Snapshot giữ root/generation/phase và các bone pose/velocity hiện có; chưa thêm interpolation hoặc hoạt ảnh/model mới.

### Kết quả đã chạy và bản giao M3 r2

- **Compile/validate/build PASS**: `Logs/M3-visual-r2-build.log`. Full Play-mode regression M0a–M3 trên source cuối PASS: `Logs/M3-visual-r2-full-checks.log`, exit0. Gồm reader không Simulate vẫn có sáu transform đúng cho hai slot/bốn tư thế, wire snapshot, vật lý/ball/input/timer, ba handoff NGO offline với ACK và terminal guards. Không tính các fixture này là Cloud.
- Fixture render D3D11 trước/sau trên Windows và Editor xác nhận lỗi chồng sáu mesh tại origin được sửa. `M3VisualRender-final-Windows` có sáu ảnh/JSON cho hai slot, ba pha; sai lệch vị trí/rotation0 và đúng6 khối active. Đây là fixture offline.
- **Ba ca Cloud thật với Game view/Windows có đồ họa PASS ở cả hai peer**, mỗi ca16 frame hoàn chỉnh, tổng48. Toàn bộ renderer có đúng6 phần active/slot, sai lệch với snapshot0m/0°, không có file FAIL. Đã mở/quan sát ảnh local/remote, Ragdoll văng, Falling chỉ còn body generation mới, Getting Up và pose giữ trong reconnect/countdown. File `Logs/M3-visual-r2-evidence.json` ghi metadata/source/scene/assembly/timeline của48 frame.
- Các ca giữ Auth/slot, HP2/event1, gen2/3 đúng pha, full frozen body/root/joint velocity/resource snapshot; không lặp hit/respawn, chỉ2 player identity. Deadline không đổi qua takeover, ACK trước hạn; countdown vẫn3s. Sau resume đến Playing/gen3, protection kết thúc theo luật.
- Các lần scripted Cloud có camera-request trước khi chuyển sang capture frame hoàn chỉnh cũng giữ log. Chúng không nằm trong48 frame chính. Không dùng ảnh camera trung gian có draw data cũ để kết luận corpse-removal timing.
- Bản giao `Builds/M3Windows/DodgeDislodge.exe`: 367 file build đã so SHA256 với bản chạy kiểm tra. Thêm `Builds/M3Windows/Open M3 Windows.cmd` mở đúng M3 với profile m0a_windows/tên PlayerB. Startup bản giao8s không C# runtime exception: `Logs/M3-visual-r2-startup.log`; dừng có kiểm soát process smoke không vào phòng, không phải ca kill/reconnect.
- Source C# giữa project hiện tại và bản kiểm tra khớp; 29 file Packages/ProjectSettings giữ nguyên. Không Git, package upgrade, Cloud/billing; không xóa các bản sao/log cũ.

| Ca Cloud có frame GUI thật, thao tác scripted | Identity bị ngắt | Bằng chứng trong Logs |
| --- | --- | --- |
| Editor authority, giữa Ragdoll (age≥0,6s), Windows remote nhìn body xanh | Editor/slot0; Windows takeover | `M3VisualGUI-Editor-authority-Ragdoll` |
| Editor authority, Windows local giữa Falling (age≥0,15s), body cam | Windows/slot1 | `M3VisualGUI-Windows-guest-Falling` |
| Windows authority, giữa Getting Up (age≥0,15s), Editor remote nhìn body xanh | Windows/slot0; Editor takeover | `M3VisualGUI-Windows-authority-GettingUp` |

Ảnh tiêu biểu đã quan sát: `M3VisualGUI-Windows-guest-Falling/images/Windows-slot1-gen2-Ragdoll-Running-mid.png` (local cam đủ khối), `M3VisualGUI-Editor-authority-Ragdoll/images/Windows-slot0-gen3-Falling-Running-entry.png` (remote xanh, xác cũ biến mất), `M3VisualGUI-Windows-authority-GettingUp/images/Windows-slot0-gen3-GettingUp-ResumeCountdown-entry.png` (local body xanh giữ đúng pose trong countdown). Editor Game view tương ứng cùng thư mục, mỗi ảnh có JSON riêng.

Không coi48 frame này là bằng chứng giữ/thả chuột hoặc phản xạ điều khiển bằng tay đã đạt. Người dùng vẫn cần chạy các ca GUI ở trên với input thật và thử ngắt lại trong countdown/timeout/phòng mới. Các giới hạn mất mạng thật, kill, hai máy/hai mạng và không đo RTT vẫn giữ.

Ghi chú provenance: ca GUI Ragdoll được chụp trước thay đổi nhãn/readiness countdown r2 nên ảnh có M3 r1; code M3PhysicsRig/Dispose/RestoreBeforeAck/render capture của ca đó đã là bản sửa cuối. Hai ca GUI Falling/GettingUp dùng assembly r2 giao cho người dùng. Full Play-mode suite cuối chạy trên toàn bộ source r2. Các thay đổi sau ca Ragdoll chỉ sửa nhãn và cách HUD xét epoch của frozen motion; không sửa HP/physics/recovery deadline/ACK.
