# M0d — thử bóng và luật phản xạ / giảm tốc mới

Project: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`.
Unity 6000.6.5f1; NGO 2.13.3; Multiplayer Services 2.3.3. Không đổi package, Cloud/billing; không làm Git.

## Mở và điều khiển

- Dừng Play và đợi Unity biên dịch lại trước khi thử; dùng Editor/build Windows mới cùng schema.
- Unity: **Dodge & Dislodge → M0d → Open ball spike**, hoặc `Assets/Scenes/M0dBallSpike.unity`.
- Windows: `Builds/M0dWindows/DodgeDislodge.exe`. Dùng mã nguồn/build mới ở cả hai bên vì snapshot đã bổ sung trường.
- Editor và Windows dùng hai Authentication profile khác nhau (mặc định `m0a_editor` / `m0a_windows`). Create/Join phòng, mở panel M0d bên phải; authority bấm **TEST: set Playing** sau khi có hai capsule.
- WASD di chuyển; nhắm chuột vào sàn dưới mục tiêu. Chuột trái thử ném sệt, phải ném bổng. Tâm xuất phát 0,45 m / 1,6 m; bóng rơi ngay từ lúc ném. Sệt vàng/vệt ngắn, bổng tím/vệt dài.
- **V** hoặc nút LOCAL đổi 12/22 m/s; lựa chọn riêng đến lúc ném. **R** hoặc **TEST: reset ball** dọn bóng, giữ HP; chỉ một bóng tồn tại. Reset rồi ném mới thay thế lần nhặt/ném trong spike này.
- **TEST: restore BOTH HP to 3** chỉ authority; **[-]/[+]** thu/mở panel. **Room / recovery** mở TEST M0c; Esc mở Leave, không tự pause. Playing Leave xác nhận forfeit cả trận.
- Panel hiện shot/hit/HP, authority, tốc độ hiện tại, floor touched, grounded, damage, cutoff và số lần bật tường. Grounded là trạng thái nằm trên sàn; floor touched ghi nhớ tiếp xúc sàn suốt lần ném, kể cả khi nảy lên.

```powershell
& '.\Builds\M0dWindows\DodgeDislodge.exe' -dd-profile m0d_windows -dd-name PlayerB
```

## Luật và thông số

| Thông số Inspector (`Assets/M0d/BallSettings.asset`) | Mặc định / ý nghĩa |
|---|---|
| DamageCutoffSpeed | 8 m/s; so sánh **độ lớn toàn vận tốc**, chỉ sau tiếp xúc sàn |
| FloorDrag | 0,8/giây; giảm tốc hàm mũ trên toàn vận tốc từ tiếp xúc sàn đầu tiên, kể cả sau khi nảy lên |
| Gravity | 9,81 m/s²; tác động từ lúc ném, cả Attack và Free, trừ lúc nằm trên sàn |
| Restitution | 0,45; nảy sàn/capsule |
| WallRestitution | 1; tường phản xạ đàn hồi giữ tốc độ tại va chạm |
| MaxStep / PublishSeconds | 1/120 s / 0,02 s; nhịp publish còn chịu network tick |
| InterpolationSeconds | 0,08 s; chỉ trình bày replica, không quyết định HP |

Khi nằm trên sàn, vận tốc giảm theo `v(t)=v0*exp(-0.8*t)`: sau 1 giây còn khoảng 45% nếu không có va chạm khác. Ngưỡng không ép dừng; bóng Free tiếp tục lăn và giảm tốc. Ném sệt 12 m/s ở khoảng cách dài có thể xuống ngưỡng trước khi tới người, đúng luật mới; thử cơ bản ở khoảng x=-3 và x=+3 trước.

Attack bỏ qua người ném. Tường **không** tiêu thụ sát thương hoặc đánh dấu sàn. Chỉ sweep thật chạm mặt sàn y=0 mới đặt floor touched. Sau đó tốc độ ≤8 tiêu thụ sát thương; nếu chưa từng chạm sàn, tốc độ thấp vẫn có sát thương. Hit đối phương hợp lệ trừ đúng 1 HP và tiêu thụ ngay. Bật lại, nhảy khỏi sàn hay tăng tốc không khôi phục damage. Không có sát thương theo tốc độ.

Thông số damage/drag/gravity/restitution được chụp vào snapshot khi ném: chỉnh Inspector áp dụng cho lần ném **tiếp theo**, owner mới dùng thông số của lần ném hiện tại. Ngưỡng debug lấy từ snapshot. Không cần thay Cloud.

## Authority, sweep và snapshot

`M0dBallState` thuộc NetworkObject MatchState SessionOwner/DontDestroyWithOwner; một authority mô phỏng và quyết định HP. Visual là sphere cục bộ, không NetworkObject/Rigidbody/collider. RPC kiểm tra sender thực tế → Authentication ID/slot/lease, room/epoch/shot/generation/sequence, phase/pause và đủ hai peer.

Bóng và HP ở cùng snapshot/revision, gồm position/velocity, HasTouchedFloor/Grounded, CanDamage, shot/reset/hit ledger, wall bounce count, cursor gameplay và thông số theo shot. Pause/countdown dừng cả trọng lực, chuyển động và giảm tốc. Takeover/reconnect nhận toàn snapshot, không làm sống lại damage/hit. Timeout/forfeit/room change vẫn vô hiệu hóa request cũ và sát thương.

Sphere sweep trên capsule đứng radius 0,5 m/height 2 m và các mặt phẳng tường x=±10, z=±6, sàn y=0. Chia bước tối đa 1/120 s, tích phân trọng lực/giảm tốc đến **thời điểm tiếp xúc**; xét ngưỡng trước quyết định HP, phản xạ rồi quét tiếp thời gian còn lại, kể cả góc có nhiều tiếp xúc. Capsule di chuyển dùng sweep tương đối và nội suy lại pose theo thời điểm sau mỗi bật. Overlap đầu bước được đẩy ra đầy đủ. Nếu ngân sách tiếp xúc bất thường hết, giữ cursor tại thời gian đã mô phỏng để bước sau tiếp tục, không nhảy bỏ phần đường đi.

Log authority: SHOT, WALL, FLOOR, DAMAGE-SPENT (FloorSpeedCrossed), HIT. Một shot hợp lệ tối đa một hit/1 HP. Sphere nội suy không tự xử hit; buffer xóa khi pause/takeover/đổi phòng. DA chưa có rollback/lag compensation; pose mà authority nhận có thể chậm hơn chuyển động trên máy người né. Sweep không chứng minh độ trễ online đủ cho gameplay cạnh tranh.

## Kiểm tra của bản luật mới (10/10/2026)

| Phép thử thực sự đã chạy | Kết quả / giới hạn |
|---|---|
| Biên dịch Unity 6000.6.5f1 + validate M0d assets | Đạt; geometry, một MatchState/authority, scene/settings/material và cấu hình hữu hạn hợp lệ |
| Core physics với mặc định 8 / 0,8 | Đạt 8 tổ hợp chiều/loại/tốc độ ở khoảng 6 m, target đứng yên/di chuyển, đoạn 250 ms ở 22 m/s, overlap, một HP/hit |
| Luật mới — các ca 1–6 | Đạt wall→hit 1 HP cả chiều/độ cao; nhiều bật góc 22 m/s trong một bước, tiêu thụ toàn thời gian; capsule sát góc không kẹt; sàn thực tế từ cả độ cao; >8 còn hit, ≤8 không hit và tiếp tục lăn; tốc độ thấp chưa chạm sàn vẫn hit; magnitude toàn vận tốc; spent không hồi sinh |
| Timing quanh ngưỡng | Đạt contact trước/sau ngưỡng trong cùng bước; khoảng cách ±0,00003 m quanh mốc giảm từ 8,1 xuống 8 với bước 20 ms; giảm xuống rồi tăng lại gần đỉnh nảy giữa hai mẫu; slow free ball chạm capsule vẫn trên sàn |
| Luật mới — ca 7, snapshot | Đạt giữ ball/HP qua pause 15s và takeover, gồm sau tường chưa chạm sàn, sau sàn còn damage và sau spent; serialize snapshot nguyên khối; resume giữ cờ/damage; owner có Inspector khác vẫn dùng thông số theo shot |
| Hai peer NGO + UTP loopback | Đạt actual RPC guest spoof ID/slot bị từ chối, hai chiều 12/22, hit/HP/reset đồng bộ, pause/countdown giữ toàn snapshot, takeover/deadline, epoch/request cũ và writer cũ bị chặn. Auth/pose/election là fixture, không Cloud |
| Regression M0a/M0b/M0c | Đạt 9 nhóm room lifecycle, identity/slot/revision/late snapshot/authority, pause/deadline/ACK/countdown interruption/timeout/forfeit và callback cũ |
| Windows Development x64 | Build thành công; source/settings/scene/prefab/package được đối chiếu với project hiện tại, không đưa probe Cloud vào Assets |
| Cloud thật cho luật mới; UI/render/né WASD/mouse | **Chưa chạy**, cần checklist thủ công dưới đây |

Bằng chứng lượt cuối: `Logs/M0d-ball-rules-checks.log`, `Logs/M0d-ball-rules-build.log`, `Logs/M0d-ball-rules-manifest.json`, `Logs/M0d-ball-rules-windows-startup.log`. Các kiểm tra vật lý/NGO local không được tính là xác nhận Cloud thật.

Kiểm tra chạy trong bản sao Unity cô lập để giữ Editor người dùng mở; chỉ sao chép bản Windows và bằng chứng log về project hiện tại. Fixture NGO/UTP dùng hai peer local, Authentication/pose và election được mô phỏng, **không phải Unity Cloud**. Fixture đường dài 14 m dùng FloorDrag=0,2 để kiểm tra RPC/HP; core physics dùng mặc định 0,8 và thử ngưỡng riêng. Chưa chạy lại Cloud thật cho **luật mới**, không lấy kết quả bản cũ làm xác nhận.

## Checklist Editor + Windows cho luật mới

Ghi auth/profile, owner/epoch, shot/hit/HP, velocity/speed/floor touched/damage/cutoff trước–sau. Dùng hai bản mới, reset/HP giữa các ca; đối chiếu log authority với hình ảnh replica.

1. **Tường rồi trúng:** hai người x≈-3/+3, cùng z. Chọn 22 m/s, ném ngược về tường phía mình để bóng phản xạ qua người ném tới đối phương; lặp cả chiều và loại. WALL vẫn damage=true; đúng một HIT và 1 HP. Cần nhắm thẳng theo x, không né; 12 m/s đường dài có thể hết damage trước.
2. **Nhiều bật 22 m/s:** ném chéo vào biên/góc tránh người, quan sát liên tiếp hai tường trong một bước. Không xuyên/kẹt, wall count tăng, tường không tự đặt floor touched hay tiêu thụ damage. Nếu sau đó đã chạm sàn và xuống ngưỡng, Free là hợp lệ.
3. **Đã chạm sàn >8:** ném sệt 22 m/s, cho mục tiêu ở khoảng 6 m. FLOOR phải xuất hiện trước HIT khi bố trí đủ xa; tại HIT còn tốc độ >8, mất đúng 1 HP. Nếu chạm người trước FLOOR, bố trí xa hơn.
4. **Đã chạm sàn ≤8:** ném lệch người, chờ floor touched=true, speed≤8, damage=false; đi vào bóng nhiều lần, HP/hits không đổi, bóng vẫn lăn trước khi giảm tốc tự nhiên. Thử quanh ngưỡng, so toàn độ lớn vận tốc khi có thành phần y.
5. **Chưa chạm sàn tốc độ thấp:** trong Editor authority, tạm đặt SlowSpeed=7, Gravity=0 để cô lập trạng thái; reset rồi ném bổng vào người gần. Floor touched=false, damage=true trước hit dù <8; hit đúng 1 HP. Khôi phục SlowSpeed=12, Gravity=9,81 sau thử. Đây là cấu hình thử runtime, không lưu/build cấu hình khác; snapshot gửi thông số hiện tại sang Windows.
6. **Damage đã tiêu thụ không hồi sinh:** sau hit hoặc ngưỡng, tiếp tục cho bóng bật tường/tiếp xúc capsule, HP/hits không tăng. Có thể tạm tăng cutoff=25 trước lần ném 22 m/s để dễ quan sát bóng Free vẫn nhanh/bật; reset Inspector về 8 sau thử. Chỉ reset+shot mới được damage=true.
7. **Pause/reconnect/takeover:** ném gần tường rồi TEST ngắt ngay sau WALL (bổng cho thêm thời gian trước FLOOR), và ném sệt rồi ngắt sau FLOOR; lặp guest và writer TEST 6s. Khi pause xác nhận, position/velocity/floor touched/grounded/damage/shot/hits/HP đứng yên, countdown 3s cũng giữ. Reconnect cùng ID/slot, đúng 2 capsule/1 MatchState/một sphere; takeover giữ snapshot/deadline/thông số. Resume cùng vận tốc, không xử lại hit.
8. **Ngắt lại/countdown/stale:** ngắt trong countdown; reset/fire bị chặn và countdown cũ không bật gameplay. Hủy recovery rồi vào phòng mới: không bóng/debug/phục hồi cũ. Timeout 20s/forfeit cả hai chiều: MatchEnd và damage=false; callback/request muộn không hồi sinh trận.
9. **M0a/M0b:** Waiting creator Leave đưa guest về menu; guest leave/rejoin đúng ID/slot; room mới HP3/3 và Absent/shot0; room đầy và mã đóng bị từ chối, sau đó dùng mã mới được.
10. **Di chuyển/độ trễ:** hai chiều × loại × 12/22 với WASD né/cắt ngang. Ghi request→snapshot và RTT thực sự đo, tách lệch hình khỏi sai HP. Hai máy/hai mạng, loss/jitter, mất mạng thật/kill vẫn phải thử riêng; TEST NGO không chứng minh các ca đó.

## Bằng chứng lịch sử trước thay đổi luật

Bản M0d trước luật phản xạ/giảm tốc đã chạy Cloud thật: Editor batch + Windows headless cùng máy, profile probe riêng; 12 hit/shot, đúng HP, spoof slot bị từ chối; guest/writer TEST 6s giữ Free ball sau hit, đúng ID/slot, countdown và takeover. Transport RTT 45–60 ms, reader request→snapshot 101,0–133,2 ms, writer local 0,9–1,3 ms, không injected latency. Đây là số đo **bản cũ**, không phải phép thử luật mới; không chứng minh UI/né chuột hoặc Attack sau bật tường/sàn của bản mới.

Bằng chứng lịch sử ở `Logs/M0d-cloud-editor2.log`, `M0d-cloud-windows2.log`, `M0d-cloud-evidence.json`, timeline và probe source (ngoài Assets/build). Cuối lượt cũ có warning lobby not found sau COMPLETE khi creator xóa phòng trước guest Leave. Không thay lịch sử đó thành kết quả chạy mới.

M0c giao diện TEST/re-interruption/cancel-new-room/forfeit/timeout hai chiều đã được **người dùng xác nhận trước M0d**. Mất mạng thật, kill và hai máy/hai mạng chưa kiểm chứng. Chưa có nhặt/tích lực/thu hồi/crouch/jump/dash/utilities/shrink/ragdoll/vòng đấu hoàn chỉnh.

## Xác nhận của người dùng trước M1 (10/10/2026)

Người dùng đã kiểm tra thủ công online Editor + Windows và xác nhận đạt: bật tường rồi hit; sau tiếp xúc sàn và tốc độ ≤8 m/s mất damage; sau sàn còn nhanh vẫn gây damage; pause/takeover/reconnect giữ bóng và không phục hồi damage đã tiêu thụ. Đây là kết quả **người dùng**, không phải phép thử tự động của Codex. Các mục “chưa chạy” trong bảng lịch sử phía trên mô tả lượt Codex trước xác nhận này.

M1 bổ sung crouch/jump/dash ở scene riêng. Phép thử Cloud tự động M1 dùng geometry mới, hit một lần và giữ bóng Free qua guest/writer reconnect, ghi riêng ở docs/m1-testing.md. Scene M0d vẫn giữ để đối chiếu. Mất mạng thật, kill tiến trình và hai máy/hai mạng vẫn chưa kiểm chứng.
