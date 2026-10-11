# M4b — hai ô utility, spawn, găng/glue/hồi phục



Project: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`; Unity6000.6.5f1, NGO2.13.3, MPS2.3.3. Không Git/package/Cloud/billing; các bản validation/checkpoint được giữ.



M4a GUI do **người dùng** báo đã đạt Ready, hit thật/kết hiệp/reset,3–0,hòa sau5,rematch cùng phòng, ngắt lại trong recovery countdown và Leave/forfeit. Đây không phải bằng chứng M4b đã qua GUI.



## Mở bản mới

1. Dừng Play/bản Windows cũ. Editor mở `Assets/Scenes/M4bUtilitiesPrototype.unity` hoặc menu **Dodge & Dislodge → M4b → Open utilities prototype**, Play, profile `m0a_editor`.

2. Từ thư mục Unity project:

   ```powershell

   & '.\Builds\M4bWindows\DodgeDislodge.exe' -dd-profile m0a_windows -dd-name PlayerB

   ```

3. Editor Create, Windows Join mã; lần lượt hai Ready. Preparing3s không input/timer; Playing mới có bóng/timer/spawn. Cả hai phải dùng scene/build M4b; build M4a/M3 cũ không có schema/scene mới.

4. WASD/Shift/Ctrl/Space/Alt như M1; F nhặt, Q/E dùng hai ô. Chuột trái/phải giữ/thả sệt/bổng; R hủy. Esc mở phòng, trong glue preview thì chỉ hủy preview trước.



## Luật và thông số

Inspector: `Assets/M4b/UtilitySettings.asset`.

- Kho Q/E cố định, cho phép cùng loại, mỗi món một lần. F trong1,2m: authority ưu tiên bóng Free hợp lệ khi tay trống, rồi utility gần nhất đúng nửa sân/kho còn ô. Kho đầy không đổi món, Q trống không kéo E sang.

- Spawn đồng lịch sau20s Playing rồi mỗi20;1 món/bên, random loại1/3 và vị trí độc lập. Cap3 món/bên tính chung spawn/drop; tự spawn lifetime30 gameplay; expire trước spawn. Tối đa24 candidate/side/wave, inset0,8m/radius0,25m; kiểm tra floor raycast/overlap, player/M3 bones/ball/drop. Không tìm được thì bỏ qua và ghi Skipped trong snapshot. Catch-up tối đa64 đợt mỗi frame rồi bỏ quá tải có counter; không loop vô hạn. Không Rigidbody/collider utility.

- Găng: dùng trước charge, không stack/dùng khi đang charge. Full0,5s,12–22 ×1,3 =15,6–28,6m/s, damage1. Hủy tích/reject shot/thu hồi/chuyển lượt/đổi body giữ buff; accepted throw tiêu buff atomic cùng shot. Shot lưu GloveApplied/AppliedChargeSeconds/ShotSpeedMultiplier và vận tốc thực. Hết hiệp xóa buff.

- Glue: Q/E mở preview riêng radius2m. L đặt/R hoặc Esc hủy; center trên floor đối phương, vòng được lấn biên. Q/E cùng ô khi preview hủy; ô khác hủy preview cũ rồi chọn/dùng món ô mới nếu hợp lệ. Bắt đầu preview hủy charge/heal, giữ bóng; chuột selection bị fence nên không đồng thời charge/throw, kể cả release sau cancel/confirm.

- Region glue tồn tại5 gameplay, ảnh hưởng cả hai nếu grounded; walk/sprint/crouch ×0,5, không stack vùng. Grounded trong vùng khóa bắt đầu jump; người đã airborne hoàn thành cú nhảy, đáp xuống vùng mới khóa. Exit/expiry trả lại điều khiển, không lưu khóa vĩnh viễn. Cấm start dash trong vùng; dash đang chạy quét segment-circle và cắt tại entry, cooldown không refund. Không damage/force bóng; center/placement do authority quyết định.

- Heal: Q/E khi grounded đứng/crouch/đi/chạy, HP1/2 tự dừng và hồi ngay; giữ bóng. Không bắt đầu jump/dash/protected/outside Playing. W/A/S/D/Shift đang giữ phải release rồi press mới hủy; không tự chạy lại sau complete. Hủy charge, deadline2,5 gameplay; hoàn tất +1HP max3 rồi tiêu đúng ô. Di chuyển/hit/jump/dash/charge/dùng món khác hủy, giữ món và đưa progress/deadline về0, không auto restart. HP đầy/ragdoll/falling/getup/HP0 không bắt đầu hoặc hoàn tất. Input intent movement/jump/dash cũng hủy ở local, authority kiểm tra motion/body. Ball30 vẫn chạy.

- M4a authority xử lý hit → utility maintenance → shrink seam (chưa shrink) → heal nếu hai người còn sống → common elimination resolver. Hit gây protection hoặc HP0 cùng bước ngăn heal, không hồi sống lại.



## Snapshot, recovery và riêng tư

Inventory/buff gắn Auth slot trong MatchState, không nằm trên body bị xóa. Snapshot có6 drop slots/16 zone slots, ID/type/position/deadline, wave/nextspawn, inventory/item ID, queued glove, charge flag không chứa kiểu ném, heal cell/item/body/deadline, params và client/sequence. Zone cap16 có kiểm tra reject/giữ món khi đầy; không thêm region vô hạn.

RPC SendTo.Owner/InvokePermission.Everyone xác thực NGO sender→Auth/session membership/current lease và room/match/round/epoch/body/input/item token. F dùng ledger bóng; action utility ledger riêng. Request lặp/hiệp cũ/expired item không tạo thêm effect.

Pause/countdown freeze gameplay clock, floor/region/spawn/heal lifetime; snapshot hiện tại theo DA takeover. Preview/focus/menu/body invalid hủy local, giữ món; Q/E giữ từ focus/menu phải release rồi press mới. Heal hợp lệ qua recovery giữ deadline/progress, ACK cần snapshot và utility visuals dựng xong, không tự complete trong pause. Local terminal không có authority chỉ dừng utilities, không tự chốt winner.

HUD chỉ hiện inventory/buff/heal/preview của local; drop type và glue đã đặt công khai. DA trusted peers giữ full snapshot để takeover, gồm inventory; chưa có cơ chế chống client đọc snapshot qua code/debug. Đây là riêng tư trình bày, không phải bảo mật dữ liệu trước đối thủ sửa client.

Floor query hiện dùng rect trong snapshot và raycast floor thực cho spawn/placement; đây là điểm nối shrink, chưa triển khai shrink.

Đã đối chiếu source API package cài và [NGO2.13.3 RPC](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/message-system/rpc.html), [Physics.OverlapSphere](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Physics.OverlapSphere.html).



## GUI — một người, một màn hình

Chuyển lần lượt cửa sổ, thu panel bằng [+]/[-] để nhìn sân. Editor chọn Game view rồi Shift+Space để phóng lớn; Windows dùng cửa sổ khoảng1280×720. Có launcher `Builds/M4bWindows/Open M4b Windows.cmd` với profile `m0a_windows`, tên PlayerB. TEST chỉ authority dùng được, là fixture cấp món/spawn/HP2, không bằng chứng chơi normal/giữ-thả chuột.

1. **Kho/spawn:** để hai Ready/Playing, quan sát20s mỗi bên một món có tên/màu. Đến F nhặt, thử hai món cùng loại, kho đầy và Q trống/E giữ ô. Chờ thêm30s để xem expire/cap3 và đợt cùng lịch. Đặt utility gần ball bằng TEST để thử F ưu tiên ball, nhấn F tiếp mới utility. Đứng sát utility/WASD/jump/dash/ball không đẩy đồ.

2. **Găng:** TEST cấp hai glove; Q kích, E bị từ chối/không mất món. Nhặt ball, giữ đầy0,5s; giữ không tự ném, R/menu/focus/Shift/jump/dash hủy giữ buff/30s. Thả lần mới thấy15,6–28,6 trong M2 debug, đúng1HP. Thử cả sệt/bổng, cả người local/remote, Q/E khi đang charge bị từ chối. Ragdoll/respawn giữ đồ/buff.

3. **Glue:** cấp glue khi đang Held/charge. Q/E mở preview, vẫn đi được; thử center sân mình/sai floor (giữ món), center đối phương hợp lệ (tiêu đúng ô). R/Esc hủy không bắt đầu bổng/mở menu; L confirm rồi release không ném ball. Đổi ô trong preview; click UI/focus/menu không đặt muộn. Xem cả hai peer cùng region; walk/sprint/crouch chậm50%, Space grounded trong vùng bị từ chối; nhảy từ ngoài vào vẫn hoàn thành rồi landing khóa Space. Ra khỏi vùng/hết hạn nhảy lại được. Dash từ ngoài cắt tại entry/cooldown vẫn chạy; hai vùng không slow25%; đủ5s biến mất.

4. **Heal:** TEST HP2 +heal, giữ W/Shift rồi Q/E để tự dừng, giữ phím cũ không hủy; thả/nhấn mới hủy. Đứng/crouch cũng dùng được, sau2,5s +1 và mất đúng ô; HP3 không tiêu. W/jump/dash/charge/dùng khác/hit giữa chừng giữ món, dừng không tự hồi. Cầm ball gần timeout30 để xác nhận vẫn chuyển lượt đúng, không reset. Đặt opponent vào đường bắn, chuyển cửa sổ ném khi heal gần hoàn tất: hit trước/không hồi HP0.

5. **Recovery/reset:** TEST retry6s hai chiều lúc inventory/buff pending, floor/region giữa lifetime và heal giữa progress; freeze15 thực/countdown3, đúng IDs/remaining/buff, không spawn/consume lần nữa. Ngắt lại trong countdown, cancel/timeout rồi room mới không effect cũ. M4a hiệp/trận/replay dọn utility/region, spawn trở lại sau20 Playing. Mạng thật/kill/two networks phải thử riêng.



## Kết quả checkpoint trước thay đổi khóa jump/hồi2,5s

Các kết quả và thông số1,5s trong phần lịch sử dưới đây thuộc build trước; bằng chứng luật mới nằm ở phần cập nhật cuối tài liệu.

Checkpoint ưu tiên đã compile/validate/regression/build PASS: `Logs/M4b-checkpoint-build-r2.log`; giữ build riêng `Builds/M4bPriorityCheckpoint` và source/hash trong Logs.

Full offline `Logs/M4b-offline-full.log`: M4b inventory/spawn/glove/glue/heal/timer/serialization/scope/input fence, M4a round/rematch và regression M0–M3 pure/native/NGO loopback PASS. Fixture Auth/Lobby/input không phải Cloud hoặc GUI manual.

Bản cuối `Logs/M4b-build-release.log`: compile, validate scene/config và regression M4b/M4a PASS; build exit0. Đã chép đủ367 file vào `Builds/M4bWindows` và đối chiếu SHA256 từng file (`Logs/M4b-delivery-build-manifest.json`). Source khớp bản đã build; Packages và ProjectSettings không đổi trừ EditorBuildSettings đăng ký scene (`Logs/M4b-source-config-validation.json`). Startup executable đã bàn giao chạy8s không exception: `Logs/M4b-delivery-startup-smoke-final.log`. Dừng smoke riêng không phải test kill/recovery.

### Cloud thật — scripted, cùng máy
Hai Authentication profile `m4b_loop_editor`/`m4b_loop_windows`, MPS production/asia-southeast1/NGO DA, không fixture Lobby. Món/HP/pose kiểm tra được cấp bằng TEST/script; nhặt/dùng/đặt/ném đi qua production RPC. Mỗi dòng dưới có **host.PASS + guest.PASS, Editor/Windows exit0/0**, không exception hoặc tự bỏ Error Pause trong log của các ca đạt:

| Bằng chứng trong Logs | Ca thực sự đã chạy |
|---|---|
| M4bCloud-glue-heal-r3 | HP2 fixture, hai bên heal1HP/1,5s; đặt sai giữ món, đặt đúng tiêu; hai zone overlap công khai/hết5 gameplay |
| M4bCloud-inventory-glove-r5 | Hai glove/Q-E fixed/no stack; spawn15 thực hai bên và F production nhặt; hai cú ném sệt boost28,6m/s/hit1HP; inventory qua thay body; round2 dọn utilities |
| M4bCloud-recovery-heal-authority | Editor authority TEST shutdown NGO/retry6s; Windows takeover, giữ heal còn1,252/1,365 gameplay, snapshot/deadline/ACK/countdown3; hồi tiếp và consume một lần |
| M4bCloud-recovery-buff-guest | Windows guest TEST retry6s; cùng buff chờ, snapshot và deadline; hai player identity qua countdown/resume |
| M4bCloud-recovery-world-windows-authority | Đảo creator/authority: Windows shutdown/retry6s, Editor takeover;4 floor items/ba loại và2 production glue zones giữ ID/deadline/lifetime/nextspawn/buff; full snapshot khớp trước resume |

Có22 ảnh camera native từ hai ca có đồ họa. Đã mở xem ảnh Editor/Windows của spawn, hit và active-world trước recovery/countdown: găng vàng, glue xanh, hồi dấu cộng đỏ và hai vòng công khai hiển thị đúng vị trí. Đây là **renderer thật với thao tác scripted**, chưa phải người dùng tự F/Q/E/giữ-thả/preview. Tham khảo `M4bCloud-recovery-world-windows-authority/host-world-before-recovery.png`, `guest-world-before-recovery.png`, `host-utility-recovery-countdown.png`; ảnh resume chụp sát lúc peer bắt đầu cleanup, không dùng số ready trên ảnh đó để đánh giá reconnect.
Trong ca găng, log replica nhận kết quả hai hit chậm khoảng80/94ms so với authority trên cùng máy. Đây là chênh timestamp log/quan sát state; không phải phép đo RTT, không có latency injection và không chứng minh gameplay dưới độ trễ cao.

Reconnect các ca trên dùng TEST NGO với internet hoạt động, hồi trong deadline15 gốc. Ca Editor authority: disconnect UTC11:27:04.619; survivor freeze04.705, retry sau6s, restored ACK/countdown UTC17.63–17.69, deadline vẫn29.171 theo clock NGO, resumeAt30.128; heal tiếp sau countdown. Ca Windows authority: disconnect11:30:25.032; survivor freeze25.134, ACK37.89–37.97, deadline vẫn38.229, resumeAt39.050. Timeline chi tiết nằm trong Editor.log/Windows.log/host.txt/guest.txt.

### Attempt không đạt và giới hạn
Giữ riêng initial attempts `M4bCloud-inventory-glove-final` (Windows UTP failed trước scene sync), `...-r2` (initial SDK Create không hoàn tất, guest không nhận mã); không coi lỗi đó là utility PASS hoặc kết luận chắc chắn lỗi Cloud.
Native r3/r4 kết nối được nhưng harness host tiêu Q trước khi guest xác nhận fixture ban đầu; guest không gửi Use và chờ điều kiện đã bị thay đổi. Thêm barrier **chỉ trong harness** trước dùng món, r5 đạt. Production authority/identity/generation/timer guard không bị bỏ; log FAIL/cancel vẫn giữ.

Chưa kiểm chứng manual GUI input Editor/Windows, glue preview mouse/hủy UI, slow/jump/dash online bằng điều khiển thật, heal cancel/hit cùng bước trên Cloud, GUI boosted bổng (Cloud scripted mới đã chạy ở phần cập nhật), reconnect utility lúc đang ragdoll, ngắt lại countdown/timeout/phòng mới của M4b qua GUI, mạng thật, kill, hai máy/hai mạng hoặc RTT. Các điều kiện này có kiểm tra offline tương ứng ở mức rules/input fence; không đổi thành online PASS.
Checkpoint ưu tiên riêng vẫn giữ. Chưa shrink/clone/flash/art/hoạt ảnh chuyển bóng; không Git/package/Cloud/billing. Chỉ mục bằng chứng: `Logs/M4b-evidence-index.json`. Tiến độ và phần cần thử tiếp: `docs/m4b-progress.md`.





## Cập nhật khóa jump, hồi2,5s và xác nhận găng — 11/10/2026

Dùng scene/build M4b ở phần mở bản mới. Asset thật `Assets/M4b/UtilitySettings.asset` có `HealSeconds: 2.5`; scene tham chiếu đúng asset này. Dừng Play rồi Play lại và mở Windows mới/phòng mới để snapshot params dùng cấu hình mới. Build/archive ưu tiên cũ được giữ nguyên, không dùng để kiểm tra luật mới.

Grounded trong glue: Space không bắt đầu jump; slow50% và chặn/cắt dash giữ nguyên. Airborne từ ngoài vẫn hoàn thành cú jump; landing trong vùng mới khóa. Overlap kiểm tra union, một vùng hết hạn vẫn bị khóa nếu còn vùng khác; exit/last expiry trả điều khiển. Không có cờ khóa vĩnh viễn trong snapshot.

M1 vẫn đồng bộ chuyển động từ người sở hữu. Riêng fresh jump M4b đi qua authority kiểm tra Auth/lease/room/match/round/epoch/body/input và motion/vùng hiện tại; reply một lần được recheck tại local trước áp dụng. Menu/focus/pause/body/hiệp/owner đổi hoặc reply quá1s hủy request; không nhảy muộn sau resume. Hạn1s chỉ cho input, không đổi recovery15s. HUD local hiện jump/dash LOCKED khi grounded trong glue.

Heal2,5s +1HP/max3; cancel giữ item và xóa Healing/cell/item/body/deadline/progress. Bắt đầu lại là một thao tác Q/E mới, không auto restart. Recovery/countdown giữ deadline/progress. Hit/HP0/body Protected/round ending chặn hoàn tất cùng bước; không revive hoặc tiêu món khi canceled. HUD hiển thị remaining/2,5s theo params snapshot, không hardcode1,5.

Găng đã đúng trước sửa: `lerp(min,max,charge/full) × multiplier`, nên mặc định0–0,5s cho15,6–28,6m/s ở cả Low/High. Giữ code ném hiện có, không buff lần hai hoặc clamp22. Shot snapshot giữ GloveApplied/AppliedChargeSeconds/ShotSpeedMultiplier/LaunchSpeed/velocity. Cutoff8 và damage1 không đổi.

### Kiểm tra mới thực sự chạy

- `Logs/M4b-tuning-build-final.log`: compile, validate actual config/scene, M4b/M4a regression, Windows build PASS/exit0.
- `Logs/M4b-tuning-offline-full.log`: full rules, native PhysX và NGO/UTP loopback M0–M4b PASS/exit0. Bao gồm jump overlap/exit/expiry/air-landing/dash, scoped reply một lần/cancel/old epoch-round, heal2,5/hit-lethal-round cùng bước/cancel0/pause/wire, găng min-mid-max/Low-High/hai slot/body replacement. Auth/input/takeover fixture ở đây **không phải Cloud/GUI**.
- `Logs/M4b-tuning-delivery-manifest.json`: đủ367 file từ build, SHA256 tất cả khớp bản bàn giao. `Logs/M4b-tuning-source-config-validation.json`: source/config khớp build, Packages/ProjectSettings không đổi; M2BallRules và ball physics config giữ nguyên.

Cloud thật dưới đây là **Editor batch + Windows headless scripted**, cùng máy, hai Auth profile `m4b_loop_editor`/`m4b_loop_windows`, dùng MPS/NGO/DA thật. TEST cấp item/HP/pose/barrier chỉ là fixture; action nhặt/dùng/jump/ném đi qua production RPC. Không phải GUI WASD/Space/Q-E/chuột của người dùng.

| Thư mục trong Logs | Kết quả mới |
|---|---|
| M4bTuningCloud-glue-heal | Hai role PASS, exit0/0. Heal đủ2,5s consume/+1HP; hai glue overlap; authority từ chối grounded jump cả hai slot, sau expiry approve. Guest motion thực bắt đầu airborne sau reply; host sample chụp ngay lúc approve chưa Jumping, không dùng sample này chứng minh GUI jump. |
| M4bTuningCloud-glove-range | Hai role PASS, exit0/0. Bốn production shot: Low15,6/High15,6/Low28,6/High28,6, hai chiều; snapshot boost đúng, mỗi hit đúng1HP, cutoff8. ChargeStart/Cancel không tiêu buff; inventory đi qua ragdoll/thay body giữa hit. |
| M4bTuningCloud-recovery-heal | Hai role PASS, exit0/0. Editor authority TEST NGO/retry6s, Windows takeover; heal còn2,216/2,338 gameplay giữ nguyên cùng utility/ball/body/loop snapshot, hai identities, ACK/countdown3 rồi hồi tiếp đúng một lần. |

Timeline reconnect UTC11/10: disconnect15:23:25.775, survivor freeze25.866 (game0.450), restored snapshot38.592, ACK/countdown38.652–38.705, hồi sau resume43.990–44.068. Deadline NGO29.132 giữ nguyên; resumeAt29.926. Không tăng15s hoặc bỏ snapshot/ACK. Mỗi thư mục giữ Editor.log/Windows.log, host.txt/guest.txt, host.PASS/guest.PASS; chỉ mục `Logs/M4b-tuning-evidence-index.json`.

### GUI cần thử lại — một màn hình

1. Editor mở M4b scene, Game view Shift+Space; chạy Windows mới bằng command đầu tài liệu, Alt+Tab giữa hai bên, Create/Join/Ready. Thu panel để vùng sân nhận input. Dùng TEST cấp món/HP2 để chuẩn bị ca; sau đó kiểm tra bằng phím/chuột thật.
2. Glue: đặt hai vùng chồng nhau; Space khi grounded trong vùng phải không nhảy, HUD LOCKED, slow vẫn50%. Nhảy từ ngoài vào: hoàn thành cú jump, landing rồi Space bị chặn. Ra ngoài hoặc đợi vùng cuối hết5 gameplay: Space hoạt động lại. Dash từ ngoài vào bị cắt/cooldown không refund. Lặp cho local/remote và hai bên authority.
3. Heal: HP2, Q/E khi đứng/crouch/đi/chạy tự dừng; đủ2,5 mới +1HP/consume. W/jump/dash/hit trước hoàn tất giữ món, thanh về0; dừng không tự hồi. Hit sát2,5 hoặc hit lethal phải hủy trước heal; round ending không hồi tiếp. Cầm ball vẫn hết hạn30 bình thường.
4. Găng: cấp hai glove, Q kích/E không stack. F nhặt, thử thả rất sớm và giữ đầy0,5s, Low/High; xem shot speed15,6–28,6, HP chỉ−1. R/menu/focus/stance hủy giữ buff/không ném muộn; ragdoll rồi trở lại vẫn còn buff chưa dùng.
5. TEST retry6s giữa heal/glue/buff: timer freeze, snapshot/ACK/countdown3, hết countdown mới tiếp tục; đổi chiều authority. Ngắt lại countdown, timeout/Leave/đổi hiệp/phòng mới không reply Space/heal/shot cũ. Fresh press sau resume phải được kiểm tra lại, không áp request trước disconnect.

**Chưa kiểm chứng trong lượt này:** GUI input thật, glue dash/air landing qua Cloud bằng phím thật, hit đúng frame hoàn tất heal trên Cloud, recovery utility giữa ragdoll/đổi hiệp và callback room mới trên Cloud GUI. Các ca biên rules/scope này có kiểm tra offline, không được gọi online PASS. Glove giữa recovery có snapshot regression offline và ca recovery-buff Cloud ở checkpoint trước; lượt mới recovery Cloud kiểm tra heal. Không đo RTT/latency injection; cùng máy/internet hiện có không chứng minh hai máy/hai mạng, mất mạng thật hoặc kill process. TEST ngắt NGO không thay bằng chứng các ca đó.

Bản executable đã bàn giao cũng được startup smoke headless: đúng `Assets/Scenes/M4bUtilitiesPrototype.unity`, không exception trong `Logs/M4b-tuning-delivery-startup-smoke.log`; kết quả `Logs/M4b-tuning-startup-smoke-result.json`. Chỉ dừng process smoke riêng sau kiểm tra; không vào phòng, không phải GUI/reconnect/kill test. Editor người dùng và các bản validation/archive vẫn giữ nguyên.


## Luật mới: tự dừng hồi, G+Q/E, lifetime đồ bỏ, spawn20/cap3

Bản mới dùng `Assets/M4b/UtilitySettings.asset`: SpawnSeconds20, Lifetime30, DroppedLifetime15, HealSeconds2,5. Cap dưới sân cố định3/side,6 drop slots. Dừng Play/bản Windows cũ, mở scene M4b và executable mới/phòng mới; các kết quả checkpoint ở trên là lịch sử, không xác nhận thay đổi mới.

- Grounded đứng/crouch/đi/chạy dùng heal hợp lệ tự dừng và bắt đầu2,5 ngay; HP full giữ món. Airborne/dash/M3 Protected/outside Playing không bắt đầu. Stop ID/motion trong snapshot, authority dùng pose dừng cho hit/action/recovery, owner áp và xác nhận stop token. Không reset resources/30 timer; stamina/cooldown tiếp tục luật M1.
- Input W/A/S/D/Shift đang giữ bị fence từng phím đến khi thả. Fresh movement/jump/dash/charge/action hủy heal, progress0 và giữ bình. Phím cũ không tự chạy sau completion/cancel/drop. Pause/countdown freeze, hit/lethal/terminal trước completion như cũ.
- Giữ G, fresh Q/E bỏ một món đúng ô; Q/E không G vẫn dùng. Không repeat khi giữ Q/E, không dồn ô. Authority tạo glyph khoảng1m theo aim rồi điều chỉnh điểm gần đó trên sàn sân mình (tối đa24 candidate), cap3/no valid floor báo HUD/giữ món. Không Rigidbody/collider mới. Găng buff không bỏ được; găng trong kho bỏ được. Drop thành công hủy heal/preview dùng đúng item; reject giữ action/item.
- Drop budget15 bắt đầu lần đầu bỏ; ID/type/budget đi theo món. Khi pickup lưu remaining từ ExpiresAt-game; ở kho không giảm hoặc auto expire, redrop dùng remaining cũ. Native spawn giữ30 dưới sân trước pickup; pickup giữ remaining, first inventory-drop giới hạn remaining xuống tối đa15. Nếu native chỉ còn0,5s thì bỏ lần đầu vẫn0,5s, không được cấp15. Floor expiry/next wave dùng clock gameplay, pause/countdown/recovery không chạy.
- Spawn đầu20 rồi mỗi20,1/bên/đợt, side cap xét độc lập, expire trước cap/spawn/drop; tổng native+dropped không vượt3. Round/rematch dọn item/inventory/buff/stop, schedule mới20. F routing/ball-first ưu tiên như trước, không sửa theo hiểu nhầm đã được người dùng giải thích.

### GUI mới — một người, một màn hình

1. Editor Game view Shift+Space; Windows mới command đầu tài liệu, Alt+Tab giữa hai bên; Create/Join/Ready. TEST HP2/heal chuẩn bị ca rồi kiểm tra bằng phím thật.
2. Giữ W+Shift, Q/E heal: phải dừng ngay, thanh2,5 chạy dù W/Shift còn giữ. Giữ qua hoàn tất không tự chạy. Thả W/Shift rồi press mới chạy; trong heal, thả rồi press W phải hủy về0/giữ bình. Thử crouch/đi/chạy, Space/dash/charge/action/hit sát completion, HPfull và airborne/dash rejected.
3. Kho hai món giống nhau: giữ G, nhấn Q một lần/giữ Q, chỉ Q bị bỏ; E giữ nguyên. Thử E, Q không G vẫn dùng. Glyph ở phía trước trên sân mình, F nhặt lại; nếu ball có ưu tiên thì F đầu lấy ball, F sau mới utility như luật cũ.
4. Sau drop chờ vài giây, nhặt lại, giữ trong kho, bỏ lại: đồng hồ floor tiếp tục phần còn lại, không trở15; giữ kho quá15 không mất món. Cố bỏ khi own floor3 hoặc không có điểm hợp lệ: giữ món và HUD lý do. Drop đang heal/preview thành công hủy đúng action; buff găng không bỏ được.
5. Chờ20/40 Playing để xem spawn độc lập, bên đầy3 bỏ qua còn bên trống vẫn spawn; expire30 native/drop remaining trước cap. TEST retry6s giữa heal/drop budget/buff và gần spawn, đếm3 rồi tiếp tục đúng snapshot/IDs/deadline/wave. Ngắt lại countdown/timeout/round reset/phòng mới không action cũ.

Bằng chứng lượt mới được ghi riêng bên dưới sau kiểm tra. GUI giữ W/Shift/G+Q/E thực tế, latency injection, mất mạng thật/kill/hai máy-hai mạng chưa được xác nhận bằng fixture hoặc headless.

### Bằng chứng lượt tự dừng/drop/spawn20 thực sự chạy — 11/10/2026

- `Logs/M4b-dropheal-build-delivery.log`: compile + validate actual scene/config + M4b/M4a regression + Windows build PASS/exit0. Scope item token cũ bị từ chối trước khi hủy heal hiện tại; HUD vẫn hiện lý do drop bị từ chối ngay cả đang heal/glue.
- Offline M4b rules: auto-stop grounded walk/sprint/crouch; W+Shift fence release/fresh/giữ qua completion; fullHP/air/dash/Protected/phase; cancel0/item kept/2,5/hit-lethal-round ưu tiên; stop token/resources; drop đúng ô/duplicate IDs/own floor/no floor/full; pickup-redrop13 không15/inventory budget frozen; spawn/drop cùng tick không vượt3, expiry trước cap, bên đầy bỏ qua độc lập, pause/wire/old round/terminal. Đây là input/pose/rule fixture, không phải GUI.
- `Logs/M4b-dropheal-delivery-manifest.json`:367 file bàn giao có SHA256 khớp build. `Logs/M4b-dropheal-source-config-validation.json`: source/config khớp validation; Packages/ProjectSettings không đổi; logic luật bóng M2, movement rules M1, ragdoll M3 và match rules M4a giữ nguyên. Stop pose được nối vào query hit/action và recovery cache, không đổi routing F.

Ba ca sau dùng **Cloud thật Auth/MPS/NGO/DA, Editor batch + Windows headless hai profile cùng máy**. Mỗi ca host.PASS/guest.PASS và exit0/0. TEST/script cung cấp inventory/HP/pose/running/điểm hiệp; use/drop/F/shot/recovery đi qua production RPC. Không phải bằng chứng GUI phím G/Q/E/W/Shift hoặc chuột thật.

| Thư mục Logs | Kết quả |
|---|---|
| M4bDropHealCloud-actions | Hai slot đang chạy scripted được authority chấp nhận heal rồi owner xác nhận stop token/velocity0; cancel giữ bình/progress0. Drop Q giữ E cùng loại, duplicate RPC không tạo bản sao; production F nhặt ID cũ, giữ ở kho không giảm budget, redrop còn13,489/13,363s; full3 từ chối E giữ món. Expiry theo remaining, round reset dọn sạch và lịch20. |
| M4bDropHealCloud-recovery | Editor authority TEST NGO/retry6s; Windows takeover. Heal còn2,256/2,366 gameplay cùng stop token/motion và hai đồ bỏ còn budget, full utility/ball/body/loop snapshot giữ chính xác qua ACK/countdown3. Sau resume hoàn tất heal+1/consume một lần. Deadline15 gốc không reset. |
| M4bDropHealCloud-spawn20 | Wave1 thực ở game20,020 trên authority/20,088 replica, một item mỗi bên với ID5/6. F production nhặt đúng ID; hai boosted shot28,6 đúng1HP, thay body giữ kho/buff còn lại, round2 reset utility PASS. |

Timeline recovery UTC: disconnect16:13:34.199, survivor freeze34.290 (game0.528), snapshot phục hồi16:13:47.056, ACK/countdown47.116–47.179, heal sau resume52.480–52.574. Deadline NGO28.892 không đổi, resumeAt29.726. Thư mục giữ Editor.log/Windows.log, host.txt/guest.txt, marker PASS; không có Error Pause hoặc exception trong ba ca đạt.

Chưa thử GUI thật trong lượt này; đặc biệt thả/nhấn lại W+Shift, G+Q/E/preview, hit sát completion bằng điều khiển thật. Hit cùng bước/expiry cùng tick và callback item/hiệp cũ có offline regression; Cloud actions có duplicate RPC/round reset, không thay kiểm tra mọi callback phòng cũ. Recovery Cloud mới theo chiều Editor authority; Windows authority/mất mạng thật/kill/hai máy-hai mạng/latency injection chưa chạy ở luật mới. Kết quả TEST NGO không chứng minh mất mạng thật.

Ca biên lifetime bổ sung offline: native spawn30, pickup tại29,5 giữ0,5s trong kho, drop tại40 thì expires40,5 (không55). Lifetime giảm chỉ dưới sân, lần drop đầu chỉ cap xuống15 chứ không tăng remaining; GUI nên thử món spawn gần expiry cùng ca pickup/redrop bình thường.

Bản bàn giao cuối: compile/validate/M4b+M4a/build PASS/exit0 tại `Logs/M4b-dropheal-build-complete.log`. Full native/offline/NGO regression sau lifetime patch PASS/exit0 tại `Logs/M4b-dropheal-offline-final-lifetime.log`; bản cuối thêm pure regression bỏ qua reset phím khi input/menu/focus không hoạt động (`M4bHealInputFence.Sample(..., observeRelease:false)`), không coi reset device là người dùng thả phím. Ba ca Cloud phía trên chạy trước hai bổ sung cuối native remaining<15/focus fence; chúng không chứng minh hai ca biên đó trên Cloud hoặc GUI. Các ca biên mới có offline PASS trong build cuối, cần GUI riêng.
Startup smoke bản đã bàn giao: `Logs/M4b-dropheal-startup-complete.log`, đúng scene M4b, không exception, không join room; không phải GUI/recovery/kill test. Chỉ mục bằng chứng `Logs/M4b-dropheal-evidence-index.json`; manifest/source-config validation đã được cập nhật theo build cuối. Giữ Editor người dùng, archive và validation; không Git/package/Cloud/billing.

## Điều tra F nhặt utility — 12/10/2026

Hai ảnh Windows báo Playing/CONTROLLABLE nhưng giữ “Body protected/unavailable” hoặc “Glove consumed on accepted shot” không có request ID/thời điểm. Chúng không xác định được quyết định cho F mới. Đã đọc input, session/UI focus, charge/preview, RPC/ledger, body generation, ball/utility selection, inventory/snapshot và renderer. Player.log cũ trong LocalLow/DefaultCompany/Dodge_Dislodge có action/shot/focus nhưng không trace F bị chặn/return sớm. Không thể gán chính xác từng ảnh cho một nhánh từ log cũ.

**Nguyên nhân có bằng chứng source + fixture trước sửa**: M2Prototype dùng chung inputReason của mouse charge cho F; PointerOverUI, OutsideGameView, NoMouse hoặc one-frame UtilityPreviewOrMouseFence làm mất press dù keyboard/GameView focus và body hợp lệ. Utility fallback chỉ chạy khi ball ShotId/ResetGeneration còn khớp: một thay đổi bóng trước khi authority nhận F có thể bỏ qua utility hoàn toàn, dù cùng Auth/slot/body/hiệp và utility đúng tầm. Tick utility còn ghi Body protected/unavailable khi ragdoll rồi không xóa khi Playing, trong khi Protected của M3 được suy trực tiếp từ phase; LastReason là lịch sử action, không phải reply F. Baseline offline Unity exit0 lưu ở Logs/M4b-pickup-baseline.log. Không coi fixture baseline là đã tái hiện GUI của người dùng.

**Sửa**: F dùng gate keyboard riêng (focus/menu/room/control/Playing/recovery/body/glue preview); không phụ thuộc hover hoặc mouse throw fence, không buffer/retry. Preview vẫn chặn có lý do. Ball hợp lệ/current token ưu tiên; utility hợp lệ gần nhất được fallback bằng cùng ledger một press, không cần token bóng còn khớp. Room/match/round/epoch/body/input/Auth binding vẫn được authority kiểm tra; mỗi request có sequence chống lặp, không tăng range hoặc bỏ protection. Request bóng cũ không nhặt lại bóng/đổi quyền; callback hiệp cũ không cấp utility. MotionFor dùng canonical replacement pose đã được authority lưu khi owner chưa xuất bản body generation mới, cùng cách Poses và renderer đã dùng; chỉ cho Playing và motion hợp lệ đúng identity/generation. Không đổi luật bảo vệ M3.

**Trace/HUD**: [M4b F] ghi UTC + realtime, ID (ghép slot/match/round), PRESS/SEND/RECEIVE/AUTHORITY-WORLD/DECISION/CLIENT-RESULT/CLIENT-SNAPSHOT/CLIENT-RENDER. Có phase/protection/control/remaining/body-input generation, bound identity boolean, ball token, player feet, từng item ID/type/side/position/distance/lifetime/floor, Q/E và commit revision. Không log token/credential hoặc Authentication ID. HUD F có ID/thời điểm, Input blocked, Waiting for authority, Authority rejected, hoặc snapshot confirmed; action LastReason được gắn nhãn riêng trong panel mở. Scope hiệp/phòng/epoch mới dọn kết quả cũ; reply từ owner/room/hiệp/epoch cũ không thay đổi HUD/gameplay. Không có tự spam F.

### GUI cần thử, một màn hình
- Chạy bản M4b mới và Editor cùng schema, profile riêng. Thu panel khi cần quan sát; lần lượt chuyển cửa sổ để điều khiển.
- Đứng trong1,2m của item cùng sân, kho có ô trống: press F một lần, xem ID mới và kết quả. Giữ con trỏ trên panel utility/ball rồi thử F; hover không chặn keyboard, Esc menu/glue preview vẫn chặn đúng lý do.
- Thử Q trống/E Glue và Q Heal/E trống; găng chưa dùng/đang buff/sau accepted shot; sau heal/cancel/drop; item native và nhặt–bỏ lại. Ball hợp lệ ưu tiên, ball đối phương/Attack/không đủ tầm vẫn fallback utility.
- Sau mỗi hit, quan sát Ragdoll/Falling/GettingUp; F bị chặn. Khi vừa Playing/CONTROLLABLE thử fresh F, rồi đóng menu/đổi focus/thả rồi press mới. Không giữ F để tự nhặt nhiều.
- TEST reconnect/takeover hai chiều, hiệp mới/phòng mới; press cũ không tác động. Mất mạng thật/kill/hai máy/hai mạng vẫn chưa kiểm chứng.

### Khi gặp một lần lỗi
Ghi ID/thời điểm HUD F, mã phòng (không gửi token), cửa sổ nào vừa press và ảnh inventory/body/item. Giữ cả log Editor và Windows trước khi chạy lại. Windows mặc định: %USERPROFILE%/AppData/LocalLow/DefaultCompany/Dodge_Dislodge/Player.log; có thể mở bằng nút Open Log File của Development Console. Có thể launch -logFile "<đường dẫn tuyệt đối>/M4b-F-Windows.log" để giữ riêng; Editor Console → Open Editor Log. Lọc [M4b F] cùng slot/ID/match/round: PRESS mà không SEND là gate client; SEND không RECEIVE là đường RPC/authority; DECISION nêu reject và khoảng cách thực; CLIENT-RESULT không snapshot/render là replication/presentation. Nếu ID không đổi, F chưa được quan sát trong Game view: cung cấp thời điểm/focus, không tự kết luận lỗi authority/găng.

Kết quả chạy của lượt này được bổ sung sau khi hoàn tất; GUI bàn phím thật không được thay bằng scripted Cloud.

### Kết quả thực sự chạy cho F mới
- Offline trước sửa: M4b-pickup-baseline.log exit0, xác nhận utility độc lập hợp lệ nhưng routing cũ bỏ qua khi token bóng đổi; stale Body protected message dù Playing/protection=false. Gate hover/fence là bằng chứng source, chưa là GUI repro.
- Compile/validate/build cuối: Logs/M4b-pickup-build-final.log PASS/exit0; full native/offline/NGO M0–M4b: Logs/M4b-pickup-offline-full.log PASS/exit0. Regression keyboard gate, ball priority/fallthrough, utility nearest/one item/duplicate, găng, protected/getup, timer/body takeover/ACK; các luật heal/drop/glue/match/ball cũ tiếp tục PASS. Hai build attempt ban đầu fail vì fixture đặt ball hợp lệ trong tầm mà kỳ vọng utility; sửa vị trí fixture, giữ đúng ưu tiên bóng, không nới luật để qua test. Log attempt giữ nguyên.
- Cloud thật scripted, hai Auth profile, cùng máy, Editor batch + Windows: Logs/M4bPickupCloud-audit (Editor authority) và Logs/M4bPickupCloud-WindowsAuthority (Windows authority), cả hai host.PASS/guest.PASS, exit0/0. Mỗi peer có7 lần pickup đơn PASS (dormant/active glove, cancel heal, ball priority, hai hit/respawn, hiệp mới), một protected rejection đúng và một RPC stale-ball fixture nhặt đúng utility. Đồ thử là đồ TEST cấp rồi production drop/repick, không phải GUI hoặc tự spawn thực trong lượt này. Không lặp gửi F để chờ thành công.
- Logs/M4bPickupCloud-recovery: Editor authority TEST disconnect/retry6s, Windows takeover; giữ full utility/ball/body/loop qua ACK/countdown3, deadline NGO31.084 không reset; resumeAt31.975. Sau resume, peer phục hồi và authority mới đều single pickup PASS. Hai marker PASS/exit0/0, không exception/error pause. Đây là TEST NGO qua Cloud thật, không chứng minh mất mạng thật/kill.
- Logs/M4b-pickup-correlated-example.txt nối cả hai log của Editor guest/Windows authority: ID1 slot1, SEND17:21:02.403 UTC (Auth bound, feet/item đều(6,0,-4), distance0, QGlove/Eempty, lifetime14.627); RECEIVE/authority world/DECISION accepted item4; CLIENT-RESULT17:21:02.514, snapshot/render17:21:02.528 QGlove/EHeal4 và floor item đã xóa. Scenegraph renderer trace trong headless không thay bằng chứng hình ảnh GUI.
- Bản cuối đã bàn giao Builds/M4bWindows/DodgeDislodge.exe;367 files SHA256 khớp Logs/M4b-pickup-delivery-manifest.json. Source/scene/asset/packages khớp validation tại Logs/M4b-pickup-source-config-validation.json. Startup headless bản bàn giao đúng M4bUtilitiesPrototype, không exception tại Logs/M4b-pickup-startup.log; không auto join và không là GUI test. Evidence index: Logs/M4b-pickup-evidence-index.json.
- **Chưa kiểm chứng bằng GUI thật**: keyboard F dưới con trỏ panel, press đầu sau menu/focus, preview/G+Q/E/Q-E thực, ngay frame đầu trở lại Playing, tự spawn item và phối hợp input thực. Cloud đã kiểm tra request một lần qua authority hai chiều, không chứng minh mọi input đó. Chưa nối được F trong hai ảnh cũ với branch cụ thể vì thiếu instrumentation ở log cũ; nếu còn lỗi, lấy cặp log theo ID mới bằng hướng dẫn phía trên. Chưa thử mất mạng thật/kill/two-machine/two-network/latency injection.
