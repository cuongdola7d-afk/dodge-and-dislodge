# M4c — vùng nguy hiểm, luật hiện hành 12/10/2026

Project: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`.
Scene: `Assets/Scenes/M4cArenaShrinkPrototype.unity`.
Menu: **Dodge & Dislodge → M4c → Open arena shrink prototype**.
Unity6000.6.5f1, NGO2.13.3/MPS2.3.3 giữ nguyên.

Luật này thay thế bản M4c mất sàn. Báo cáo cũ giữ tại `Logs/M4c-testing-before-danger.md`; PASS cũ không chứng minh luật mới. Editor/Windows phải dùng scene/build mới cùng snapshot schema.

## Mở bản mới — một người, một màn hình

Thoát Play scene cũ rồi mở M4c. Editor profile `m0a_editor`, PlayerA.
Từ thư mục project thật:
```powershell
& '.\Builds\M4cWindows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name PlayerB
```
Editor Create; Alt+Tab Windows Join code. Chờ **Game ready2/2**, hai bên Ready → Preparing3s → Playing. Alt+Tab điều khiển từng cửa sổ, click vùng sân/Game view để lấy focus khi cần.

WASD/Shift/Ctrl/Space/Alt: đi/chạy/crouch/jump/dash. Chuột aim; F press mới ưu tiên bóng hợp lệ rồi utility gần nhất1,2m. Trái/phải giữ–thả ném sệt/bổng, R hủy. Q/E dùng, G+Q/E bỏ đúng ô. Heal grounded tự dừng2,5s/+1HP; phím đi cũ cần thả–nhấn lại. Găng15,6–28,6m/s/full0,5; glue slow50%/grounded jump-lock/dash-stop. Mỗi lượt một cú ném, pickup15/prep30/wrongside rest+2/outside1, cap3/spawn20/lifetimes và trace F giữ nguyên.

Panel dưới trái **M4c DANGER [+]** hiện safe dims/clock/stage, HP/cooldown/count mỗi slot, timer Free danger và receiver. Năm nút TEST near60/90/120/150/180 chỉ authority, đặt round clock tại56/86/116/146/176. Sau1s bắt đầu warning3s rồi production transition. Nút không đổi match/timer bóng/item/heal; không chứng minh đã chờ tự nhiên đủ180s.

## Cấu hình bản giao

`Assets/M4c/ShrinkSettings.asset`: CourtWidth24/CourtDepth16; mốc60/90/120/150/180, WarningSeconds3; DamageInterval1, FreeDangerSeconds1, PublishSeconds0,05. Gravity9,81 giữ cho movement/physics. `Assets/M4c/MovementSettings.asset` và `BallSettings.asset` riêng bounds12/8; assets checkpoint M1 không đổi.

| Stage | Playing hiệp | Safe area / ban đầu | Safe kích thước m |
| --- | --- | --- | --- |
| 0 | 0–60 | 100% /384 | 24 ×16 |
| 1 | 60–90 | 80% /307,2 | 21,4663 ×14,3108 |
| 2 | 90–120 | 60% /230,4 | 18,5903 ×12,3935 |
| 3 | 120–150 | 40% /153,6 | 15,1789 ×10,1193 |
| 4 | 150–180 | 20% /76,8 | 10,7331 ×7,1554 |
| 5 | 180 | 0% | 0 ×0, kết hiệp |

Physical mesh/collider/full floor luôn24 ×16 ở **mọi stage**, cả PhysicsScene riêng M3. Không tạo tường mới. Biên ngoài và vạch giữa M1 giữ; camera góc60° và khung full24 ×16 không đổi khi shrink. Safe màu sàn, danger đỏ, warning vàng phần sắp nguy hiểm. `Physical/Support` khác `Contains/Danger`; X/Z đúng safe boundary được coi an toàn, không inset theo tư thế/y.

Authority gây1HP ngay lần đầu vào danger, tiếp theo tối thiểu1 gameplay giây trên từng slot. Ra/vào không reset/bypass; jump/dash/crouch vẫn chịu. Không ragdoll/knockback/khóa input vì zone; damage hủy heal. Cooldown vùng không miễn bóng. M3 ragdoll/Falling/GettingUp bảo vệ đến khi trả điều khiển, body mới đáp safe current half. Shrink trong replacement giữ generation/deadline/y/velocity/tài nguyên và cập nhật safe landing.

180 là giới hạn: nếu cònPlaying, batch loại mọi người còn sống dù protected/jump, hòa một lần qua M4a, hủy respawn. Thứ tự hit bóng → stage/damage vùng → batch resolver → utility maintenance/heal; terminal không xử lý gameplay nữa. Round/rematch reset safe/cooldown/ball danger timer/kho/buff, giữ5hiệp/3wins.

Attack va chạm full floor/tường ở danger bình thường, vẫn theo hit1HP/floor≤8m/s. Free **grounded** trong danger liên tục1s mới recall safe current receiver; về safe trước hạn reset timer. Held/charge không zone recall. Danger timer dùng cursor vật lý, chung NextDeadline/Tick/Recall M2; timeout prep/outside ưu tiên, danger trước pickup/wrongside để không đặt hai lần. F vẫn nhặt bóng Free trong sân mình, kể cả vùng danger, nếu đúng receiver và đủ tầm; pickup hợp lệ hủy timer danger nguyên tử khi chuyển Held. Ngân sách pickup giữ luật M2, recall không cấp15 mới hoặc đổi receiver. Physical outside bounds giữ24 ×16.

Utility floor item danger xóa, inventory/buff/lifetime không reset. Spawn/drop/return/respawn safe đúng bên. Glue tác dụng phần giao safe, tâm preview/authority phải safe; vòng lấn danger không slow/jump-lock/dash-stop. Hết safe stage5 chỉ kết hiệp, không tìm điểm vô hạn.

Snapshot giữ Arena config/dims/clock/stage/next/warning/match-round/outreason, cooldown/count từng slot; Loop giữ safe dims, danger active/since/seconds của Free. Pause/recovery/countdown đứng clock, không dồn tick; floor/overlay/body dựng trướcACK, takeover không phát lại damage/recall/shrink. Deadline realtime reconnect15s/countdown3 không đổi. Giao diện glue có thể vẽ cả vòng bán kính; phần giao danger không có hiệu ứng gameplay, preview legality xét safe snapshot.

## Checklist GUI ngắn

1. Hai bên safe x±3, TEST đủ năm mốc: thấy warning3 rồi danger đỏ; safe dims đúng bảng, floor/tường/center/camera vẫn nguyên. Chờ tự nhiên một hiệp tới180 là ca riêng.
2. TEST near60, đi vào mép x≈±11: mất1HP ngay, lần tiếp theo sau≥1 gameplay giây. Về safe rồi vào lại trước1s không tick sớm; quay lại sau hạn tick ngay. Thử cả hai slot, đi/crouch/jump/dash; vẫn điều khiển và có thể thoát, không ragdoll từ zone.
3. Bắt đầu heal ở mép trước shrink: damage hủy/reset progress/giữ bình; lethal cùng completion không hồi sống lại. Bóng vẫn trúng trong zone cooldown; ragdoll/Falling/GettingUp bảo vệ zone và đáp safe, thử local/remote Windows.
4. Attack bay/lăn danger vẫn nảy sàn/tường, không recall vì zone; hit đúng1HP. Free danger đủ1s về đúngreceiver/safe; rời danger trước hạn hủy timer. Held/charge trong danger không recall, người vẫn damage. F/prep30/pickup15/wrongside2/outside1 không cấp lại lượt/budget.
5. Outer item bị xóa khi shrink, innerID/lifetime/kho/buff giữ; real20s spawn/G+Q/E safe/cap3. Glue giao mép không hiệu ứng phần danger, preview đỏ/reject giữitem. Regression F/menu/focus/charge/heal.
6. Hai bên vào danger, khi HP2/zone cooldown đang chạy dùng TEST disconnect +auto retry6s, internet vẫn hoạt động. Đồng thời có thể đặt Free ởdanger bằng fixture debug/test setup. Takeover giữ clock/HP/cooldown/ball timer, ACK+countdown3 không tick, resume phần còn lại rồi retreat. Đảo Editor/Windows authority; thử ngắt lại countdown, timeout/Leave/phòng mới.
7. Near180 với hai bên cònHP, một bên protected/jump: batchDRAW/score chỉ một lần, không body/respawn cũ. Hiệp mới fullsafe24 ×16/CD0; năm hiệp/3wins/rematch/hai Ready sạch.

## Bằng chứng và giới hạn

Kiểm chứng do agent chạy ngày 12/10/2026; không gán là kết quả GUI thủ công của người dùng.

| Kiểm tra | Kết quả / bằng chứng |
| --- | --- |
| Compile, validate scene/config/5 mốc, pure M4c + M4b/M4a, build Development Windows | PASS, Unity exit0; `Logs/M4c-danger-build-delivery.log` |
| Full offline pure/native PhysX/NGO regression M0–M4b + luật danger mới | PASS, exit0; `Logs/M4c-danger-offline-delivery.log` |
| Real Cloud scripted Editor + Windows, hai profile riêng, NGO+MPS+DA | PASS hai peer exit0, `Logs/M4cDangerCloud-delivery/host.PASS` và `guest.PASS` |
| Bản build giao tại project thật | 367 file khớp SHA256 validation build, không file dư; manifest `Logs/M4c-danger-build-manifest.json` |
| Startup bản giao, headless không join | Sống8s, scene M4c đúng, không C# exception; `Logs/M4c-danger-delivered-smoke.log`; agent dừng riêng process thử |

Offline xác nhận diện tích/kích thước và full collider, damage tức thì/≥1s/ra-vào/cooldown độc lập, normal jump/dash không clamp và vẫn damage, pause không dồn tick, cooldown vùng không miễn bóng, protection M3 và safe landing, lethal trước heal, terminal/round scope, item/glue/drop safe, Attack floor, Free1s/reset khi rời/recall một lần/giữ budget, F hợp lệ ở danger hủy recall nguyên tử, wire snapshot. Native PhysX ray thật ở safe/danger; body Falling đổi safe target giữ y/velocity/generation/deadline. Full suite còn chạy moving capsule sweep, Editor input state-machine, M2 deadline15/30/2/1 và stale request, M3 body generations/ACK, M4b heal/drop/glove/glue/inventory và M4a match loop. Các ca này không dùng bàn phím/chuột GUI.

Cloud `M4cDangerCloud-delivery` chạy readiness hai peer → Preparing3 → Playing; TEST đặt clock/pose/HP/item để thu hẹp ca, production timer và RPC pickup/throw/drop vẫn chạy. Cả hai peer xác nhận stage0–5/diện tích/floor rays/full collider/camera; warning3s; hai damage slot và reentry trước1s; inventory/buff/ID/expiry giữ khi chỉ outer item bị xóa; hai chiều authority shutdown6 + restore; Free danger recall một lần đúng receiver/budget; hai cú ném swept hit thật, từng victim HP3→2, ragdoll torso ở danger được bảo vệ, Falling/GetUp rồi controllable safe không zone hit; Attack tiếp xúc full floor trong danger còn damage; drop RPC đặt safe/xóa đúng ô; cuối180 DRAW, năm hiệp không wins → MatchEnd hòa → rematch hai Ready, matchGeneration2/safe full/reset cooldown. Round clock được TEST nhảy tới mốc; không coi là đã chờ tự nhiên180s.

Timeline Cloud bản giao (UTC, cùng máy):
| Handoff | TEST shutdown | ACK/countdown3 | Resume | Trạng thái giữ |
| --- | --- | --- | --- | --- |
| Editor authority → Windows | 07:45:41.706 | 07:45:54.605 | 07:45:57.635 | pause round60.570/HP2–2/Free remaining≈0.81s |
| Windows authority → Editor | 07:45:58.869 | 07:46:11.725 | 07:46:14.730 | pause round61.976/HP1–1/Free remaining≈0.81s |

Shutdown→ACK khoảng12.9s, trong deadline15 gốc; countdown3 có thể kết thúc sau hạn15 vì đã ACK trước hạn. Peer còn lại ghi snapshot đầy đủ vào `danger-held-0.bin/danger-held-1.bin`; probe đọc và so sánh Arena/HP/body/ball/utility trong countdown, deadline không bị cấp lại; counts không tăng khi pause/countdown và resume tiếp phần Free còn lại. Log gốc `host.txt/guest.txt/Editor.log/Windows.log`; thời gian timer là gameplay, deadline reconnect realtime.

Đã xem ảnh camera Windows thực từ Cloud: `guest-m4c-danger-warning-0.png`, `guest-m4c-danger-stage-4.png`, `guest-m4c-danger-stage-5.png`, và hai bộ `ragdoll-/falling-/getup-0/1.png`. Safe/warning/danger dễ phân biệt, toàn floor/vạch giữa không biến mất, wall South đã về biên mới; body replacement xanh/cam đáp safe. Các PNG là URP/D3D camera render offscreen, không IMGUI HUD và không bằng chứng input GUI.

Lỗi tìm được và sửa khi kiểm tra:
- Sample clock20Hz làm HUD mới bật warning hiện3.024s: publish exact tại cạnh warning, giữ production3s; pure + hai peer Cloud kiểm tra.
- Selector scene chỉ nhận tên kết thúc “ wall” bỏ sót `M0d South wall (low, ...z=-6)`, để renderer ở biên20×12 cũ: nhận cả tên có suffix, cập nhật vị trí/kích thước24×16, giữ chiều cao thấp0.15m, validate đủ bốn wall; ảnh delivery không còn vạch trắng cũ ở trong sân.
- Native Falling cần retarget safe khi shrink đổi vùng; giữ tiến trình vật lý/body generation/deadline, không teleport người controllable hoặc ragdoll cũ.
- Các attempt Cloud lỗi trước giữ nguyên log. Một fixture shutdown trước khi cả hai thấy Free danger và fixture HP3 bị publish coalescing trước peer nhận: sửa barrier test, không bỏ ACK/authority/deadline để PASS. `M4cDangerCloud-hp-observed` bị dừng vì build offline assertion làm Windows còn bản cũ; không dùng attempt đó làm bằng chứng. `M4cDangerCloud-final` và `delivery` là hai full PASS với peer cùng source/build.
- Guard bind scene movement settings sau reconnect được thêm; trace xác nhận12/8 và poses±11. Không xác định bounds sai là nguyên nhân của các fixture kẹt.

Phân biệt:
- Offline pure/native Physics/NGO: luật, collider và transport nội bộ; Auth/Lobby/election fixture không chứng minh Cloud.
- Cloud scripted: hai Authentication profile, Auth/MPS/NGO/DA thật cùng máy; pose/clock/HP/item do TEST/script, pickup/throw/drop RPC production. Không phải bàn phím/chuột GUI thực.
- Renderer offscreen: camera URP/D3D thật Windows qua Cloud, không IMGUI HUD; cần xem ảnh thật, không suy từ HP/phase.
- GUI người dùng, mạng mất thật, kill tiến trình, hai máy/hai mạng và injected latency: chưa xác nhận lượt này. TEST NGO shutdown/internet còn hoạt động không thay thế các ca đó.

Không Git, nâng package hoặc đổi Cloud/billing. Validation clone và mọi attempt lỗi được giữ.



## Editor log / Join recovery - 13 October 2026

See [log investigation](m4c-log-investigation.md) for the native Error Pause/Burst allocator chain, bounded samples, measured growth and cleanup receipt. See [network investigation](m4c-network-investigation.md) for the supplied laptop timeline and remaining two-machine questions. Recovery15s/countdown3s and gameplay remain unchanged. Offline and Cloud scripted results are documented separately; manual two-machine/reliable recovery is not claimed.

Current verification: full offline suite + asset/build PASS; native Burst fixture3 PASS; M4cLogCloud-final both exit0 (same-machine Cloud scripted). See linked investigations for measured log rates and preserved FAIL attempts. Builds/M4cWindows delivered/hashed; real GUI/laptop loss still needs manual retest.


Latest manual laptop evidence: Player (1).log is a two-PC Wi-Fi(host)/phone-hotspot(guest) initial Join FAIL on the current build. It fails before NGO connected/snapshot, with explicit BIND no-response on attempt2. See the separate new-episode timeline and Wi-Fi/hotspot role comparison in [network investigation](m4c-network-investigation.md). No runtime change or new Cloud/GUI PASS is claimed for this episode.

User manual follow-up (13 October2026): moving the laptop from phone hotspot to Wi-Fi allowed Join. This is user-reported GUI success for initial Join only; no successful-session log supplied. Real-network recovery and repeatable hotspot compatibility remain unverified. See [network investigation](m4c-network-investigation.md).
