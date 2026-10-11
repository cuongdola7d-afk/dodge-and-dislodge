# M4a — vòng hiệp/trận và chơi lại trong cùng phòng

Project: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`. Unity6000.6.5f1, NGO2.13.3, MPS2.3.3, Cloud/billing giữ nguyên.
M3 đã được **người dùng kiểm tra thủ công Editor + Windows** và xác nhận ragdoll đúng hai bên, trở lại khi còn HP, loạiHP0, phòng mới sạch và reconnect giữ tiến trình pha. Đây là kết quả người dùng báo, khác các probe M4a dưới đây.

## Mở bản mới — một người, một màn hình

1. Dừng Play/bản Windows cũ, đợi Editor compile. Mở **Dodge & Dislodge → M4a → Open match loop**, hoặc `Assets/Scenes/M4aMatchLoopPrototype.unity`, Play, profile `m0a_editor`.
2. Từ thư mục Unity project:
   ```powershell
   & '.\Builds\M4aWindows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name PlayerB
   ```
   Phải dùng M4aWindows ở cả hai bên; M3/M2 build cũ không có snapshot/scene mới.
3. Editor Create, Windows nhập mã Join. Phòng vẫn có tên hai người/mã/Leave. Panel giữa **M4a MATCH**: lần lượt chuyển cửa sổ để mỗi người bấm Ready. Chỉ một ready vẫn Waiting; Cancel ready là lựa chọn riêng, không ép đối thủ ready. Hai ready → preparing3s → Playing.
4. Đọc bên có quyền bóng ở panel M2 bên phải. WASD đi đến Free, F trong1,2m và hạn15. Held mở30s. Giữ/thả trái=sệt, phải=bổng; đầy1s12–22m/s, giữ đầy không tự ném; R hủy. Shift sprint, Ctrl crouch, Space jump, Alt dash. Đặt đối thủ đứng vào đường bắn trước, chuyển sang người ném rồi thả; không cần thao tác cả hai cùng lúc.
5. Esc chỉ mở menu, không pause. Leave trong Preparing/Playing/RoundEnd chưa chốt trận có xác nhận forfeit; Keep Playing trở lại và không thả cú ném cũ. Mất kết nối thì HUD ghi reconnect riêng; countdown phục hồi3s khác preparing hiệp.
6. Mở M4a MATCH [+] khi cần **TEST A / TEST B / TEST draw**. Chỉ authority dùng được, áp dụng cùng resolver; đây là fixture kết hiệp, không phải hit thật. M2/M3 nút TEST nhảy hiệp/HP cũ bị bỏ khỏi luồng M4a. Thu panel lại để nhìn sân.
7. MatchEnd: xem winner/draw, score/reason. Bấm Play again một bên trước, đối thủ vẫn xem kết quả. Khi cả hai bấm, về Waiting cùng mã/phòng; cần hai Ready mới bắt đầu match ID mới.

## Luật và kỹ thuật

Tối đa5 hiệp thực tế gồm hòa;3 thắng kết thúc sớm; hết5 so wins, bằng nhau hòa, không HP tie-break/hiệp phụ/timeout hiệp. Event batch seam: hit → [shrink sau này] → [heal sau này] → collect both elimination flags → common result. ResolvedRound khóa cộng điểm lặp. RoundEnd hiển thị3s và mô phỏng final ragdoll nhưng không respawn/input/damage. Chuẩn bị hiệp tiếp theo3s.

Reset HP3/stamina đầy/cooldown0, Auth/slot và wins giữ; feet(-6,0,0)/(6,0,0), aim hướng đối phương. Body/input/ball generation tăng, sphere duy nhất, FirstSide ngẫu nhiên một lần mỗi match rồi luân phiên kể cả hòa. Reset hook scoped cho utilities/buffs/glue/court sau này; chưa làm các module đó.

M4a loop/last-result/request sequences nằm cùng NetworkVariable với HP/ball/bodies, authority takeover không seed lại. ResultReason/ResultMatch/final score được giữ qua lobby, StartMatch mới reset điểm/hiệp, terminal reason không bị late timeout/Leave thay đổi. Phiên mới dùng roomID khác; request Ready/Rematch/forfeit scoped match/round/epoch; pickup/throw scoped ball/body/input generation hiện có. Private physics scene filter/renderer publish/visual ACK của M3 được giữ.

M2 thông số không đổi: pickup15s gameplay, preparation30s, charge1s12–22, cutoff8m/s chỉ sau floor, drag0,8/s, stop≤0,1m/s +wait2s, outside1s, hit bounce0,45/1HP, Free không collider với người. Preparing/RoundEnd dừng timer bóng; recovery freeze cả timer pha/vật lý, deadline15s thực/countdown3s không reset preparing/end về3. Không còn authority thì chỉ báo kết quả unavailable/cancel đúng khả năng DA.

API đã đối chiếu source package cài và [NGO2.13.3 RPC](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/message-system/rpc.html): SendTo.Owner/InvokePermission.Everyone, SenderClientId kiểm tra binding; full snapshot INetworkSerializable. Không nâng package.

## Ca GUI cần người dùng thử

**A — Ready và hit thật**
- Chỉ A Ready: không tự bắt đầu; Cancel; lần lượt cả hai Ready, preparing3 không input/F/timer15, rồi Playing. Người đăng ký ready không được đổi slot người kia.
- Ném thật đếnHP0: mỗi hit đúng1, ragdoll đủ6 khối cả local/remote; HP0 → end round/điểm đúng1. Xem final ragdoll3s, không respawn cũ; hiệp mới HP3/resources full, đúng1 player/body mỗi slot tại6m, đúng1Free và pickup15 bắt đầu Playing.
- Giữ chuột/phím khi kết hiệp, mở UI/menu/focus/R: không shot muộn hoặc hành động cũ sau hiệp mới. Free vẫn không bị walk/jump/dash đẩy.

**B — Các chuỗi điểm (fixture TEST riêng)**
- A,A,A →3–0 sau hiệp3; A,hòa,B,hòa,A →2–1 sau hiệp5.
- A,B,hòa,hòa,hòa →draw1–1; năm hòa →draw0–0.
- Dùng một cửa sổ authority, chờ Playing mỗi hiệp rồi bấm TEST; chuyển sang replica để đối chiếu score/round/result. Phân bóng luân phiên qua hiệp hòa. Không hiệp6 hoặc double điểm khi nhấn lặp.

**C — Recovery trong các pha**
- TEST retry6s ở cả authority và guest trong preparing giữa countdown, Playing/ragdoll, RoundEnd còn khoảng2s. Peer còn lại pause, deadline15 giữ; restored identity/slot/body/root/pose/HP/wins/round/ball/timer như checkpoint, ACK rồi recovery countdown3. Resume tiếp phần countdown pha còn lại.
- Ngắt lại trong recovery countdown: không callback cũ bật gameplay. Timeout15, forfeit trong chuẩn bị/kết hiệp: kết cả trận, không tự next round; mở menu Keep Playing không kẹt input.
- Mất kết nối sau MatchEnd đã chốt không đổi score/winner/reason. Timeout/cancel rồi Leave và room mới: không body/ball/recovery/handler cũ.
- TEST shutdown chỉ mô phỏng ngắt NGO khi internet còn; không phải mất mạng thật/kill process.

**D — Chơi lại và room regression**
- Chơi ít nhất hai trận cùng mã; A Play again trước, B vẫn kết quả, không tự start. B đồng ý →Waiting; lần lượt Ready lại. Match generation tăng, điểm/round reset chỉ khi match mới thực sự bắt đầu.
- Guest rời phòng chờ thì creator vẫn chờ/nhận guest mới; creator rời phòng chờ đóng phòng đưa guest menu. Mã đóng bị từ chối rồi join mã mới; phòng đầy từ chối người thứ3 không ảnh hưởng hai người.
- Đảo creator/guest, hit hai chiều, các pha M3/RPC input. Kết quả M3 người dùng đã đạt không tự được coi là M4a GUI đạt.

## Kiểm tra thực sự chạy


Đã chạy ngày 11/10/2026. Source C# và scene bản kiểm tra trong `F:\Dodge&Dislodge\_M3Validation` khớp bản bàn giao; bản sao được giữ. M4a được thêm vào Build Settings, giữ các scene cũ.

**Compile/assets/build:** `Logs/M4a-build-clean.log`, Unity6000.6.5f1 exit0/PASS. Bản bàn giao `Builds/M4aWindows` đối chiếu SHA256367 file theo `Logs/M4a-build-manifest.json`. Smoke đúng exe bàn giao8s không vào Cloud room, không exception; log `M4a-delivery-clean-startup.log`. Chỉ đóng tiến trình smoke do tác vụ mở; đây không phải test kill/recovery.

**Offline:** `Logs/M4a-offline-final.log` PASS: ready/rematch scope/replay, bốn chuỗi điểm, hòa cùng bước, giới hạn5 hiệp, luân phiên bóng, resource/generation reset, preparing/end timer qua pause/takeover, terminal và wire snapshot. Cùng suite chạy regression M0a–M3: scripted input, movement/collider, sweep22m/s, pickup15/prepare30/rest2/outside1, native ragdoll và NGO loopback. Offline không chứng minh Cloud hoặc thao tác chuột GUI.
Đã sửa sai số countdown tại đúng3s bằng tolerance nhỏ; khi guest mới vào chỉ xóa ready của slot thay đổi, giữ creator ready. Probe rematch dùng barrier cả hai đã quan sát Waiting để tránh assertion chạy đua với ready của trận tiếp theo.

**Cloud thật — scripted:** hai Authentication profile, Editor + Windows cùng máy qua MPS/DA thật. Bảy ca cuối đều host.PASS/guest.PASS, hai tiến trình exit0. State được nhận qua NGO thật; phối hợp file chỉ là test barrier. Hồ sơ `Logs/M4a-evidence.json`, raw timeline/log từng thư mục sau:

| Thư mục dưới Logs/ | Kết quả |
|---|---|
| M4aCloud-clean-real-hits-GUI | Năm cú ném sệt22m/s qua Pickup/Throw RPC và sweep production, hai chiều, mỗi hit1HP. Lần cuối A0HP/B1HP → RoundEnd0–1 → hiệp2 HP3/3, hai identity và một bóng. Không TEST HP/kết quả. Movement/input được script điều khiển, không phải người giữ/thả chuột. |
| M4aCloud-clean-scores | Bốn trận/18hiệp cùng phòng: A,A,A→3–0; A,hòa,B,hòa,A→2–1; A,B,hòa,hòa,hòa→1–1; năm hòa→0–0. TEST elimination fixture qua resolver chung. Một ready không start; một replay giữ kết quả bên kia; hai replay về Waiting; ready lại tạo match mới; phân bóng luân phiên và đúng hai player mỗi hiệp. |
| M4aCloud-clean-Preparing | Editor authority TEST shutdownNGO/retry6s; Windows takeover giữ full snapshot và thời gian chuẩn bị còn lại; ACK rồi recovery countdown3, tiếp preparing còn lại. |
| M4aCloud-clean-RoundEnd | Editor authority retry6s; giữ score1–0, hiệp1 và countdown kết hiệp, không cộng điểm/reset hiệp lại. |
| M4aCloud-clean-Windows-authority-Playing | Đảo vai Windows authority/Editor takeover; TEST retry6s giữ clock/snapshot/Playing, ACK rồi resume. Playing không có deadline hiệp tự thêm. |
| M4aCloud-clean-forfeit | Scoped forfeit chốt VoluntaryLeave/winner1, không cộng hiệp; request muộn không đổi kết quả. Replay/ready tạo match2 sạch. Actor được giữ trong phòng để thử quyết định/replay; không phải bằng chứng GUI xác nhận/Leave thật. |
| M4aCloud-clean-timeout-guest | Windows guest TEST retry20s vượt15s: survivor MatchEnd/ReconnectTimeout/winner0, không next round. Bên mất kết nối LocalStopped, retry bị vô hiệu hóa và không giả lập kết quả khi chưa nhận authoritative snapshot. |

Timeline NGO time (không phải RTT; UTC chi tiết trong host.txt/guest.txt):

| Ca | Trạng thái đóng băng | Deadline15 gốc | ACK hoàn tất | ResumeAt |
|---|---|---:|---:|---:|
| Preparing | Còn2,218s preparing |27,365|25,310|28,251|
| RoundEnd | Còn2,206s end, score1–0 |29,185|27,048|29,972|
| Windows authority Playing | Clock/snapshot giữ nguyên |33,397|31,291|34,217|

So sánh checkpoint gồm Loop/Ball/Bodies/phase clock; takeover không cấp lại15s. Recovery countdown và countdown pha riêng. Chỉ các thư mục clean-* kể trên là kết quả cuối; các lượt lỗi/hủy trước đó được giữ, không tính PASS. Probe trước có tên Start(int) bị Unity coi là lifecycle không hợp lệ; đã đổi thành BeginProbeMatch và build/test lại.

**Exception SDK cleanup được ghi rõ:** sau bốn trận, khi probe đã ghi cleanup, Editor ca scores log một `ArgumentException: An item with the same key has already been added. Key: 8`. Stack Wire publication → LobbyChannel.OnLobbySubscriptionMessage → HandleLobbyChanges → SortedList.Add thuộc MPS2.3.3, lúc Delete/Stop session. Toàn bộ assertion18hiệp đã qua và hai tiến trình thoát exit0. Không che log/sửa package; không tuyên bố log hoàn toàn sạch. Các ca cuối khác không có exception theo scan. Cần quan sát Leave/phòng mới GUI nếu lỗi SDK này tái diễn.

**GUI renderer đã quan sát:** real-hits chạy Editor Game view và Windows hiển thị thật, chụp/đọc10 ảnh native completed frame ở Preparing, Playing, final ragdoll đầu/giữa RoundEnd, reset hiệp2:
`Logs/M4aCloud-clean-real-hits-GUI/{host,guest}-*.png`.
Windows thấy ragdoll xanh nhiều khối đúng sân trái, cam sống sân phải; hiệp2 xác cũ biến mất, capsule±6m, HP3/3 và một bóng. Editor hiển thị rig đúng vị trí; Game view nhỏ724×408 có phần HUD M1 phủ phía trên sân. Đây là quan sát renderer của kịch bản Cloud, khác GUI người dùng bấm/giữ/thả chuột. HP/phase PASS riêng không thay kiểm tra renderer.

**Còn cần GUI thủ công:** nhóm A–D, ưu tiên charge/release khi chuyển hiệp, hit/body local/remote hai chiều, một Play again rồi hai Ready, ngắt trong recovery countdown, Leave xác nhận và timeout rồi phòng mới. TEST shutdown khi internet còn không chứng minh mất mạng thật/kill/hai mạng. Chưa đo RTT/latency, chưa kết luận DA đáp ứng gameplay cạnh tranh. Không Git/package/Cloud/billing, không xóa bản sao.


Mất mạng thật, kill tiến trình, hai máy/hai mạng, RTT/latency mô phỏng và gameplay cạnh tranh chưa kiểm chứng. DA giữ snapshot đã publish, không bảo đảm tick chưa publish khi authority crash. Chưa utilities/shrink/heal, ragdoll art hoàn chỉnh hoặc hoạt ảnh chuyển bóng mới. Không Git/package/Cloud/billing, không xóa bản sao kiểm tra.
