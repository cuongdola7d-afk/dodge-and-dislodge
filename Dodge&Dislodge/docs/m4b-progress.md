# M4b progress — tự dừng hồi, bỏ item, lifetime và spawn20/cap3

Project: `F:\Dodge&Dislodge\dodge-and-dislodge\Dodge&Dislodge`.
Scene `Assets/Scenes/M4bUtilitiesPrototype.unity`.
Build chơi thử: `Builds/M4bWindows/DodgeDislodge.exe`; launcher `Open M4b Windows.cmd`.

## Hoàn thành

- Grounded đứng/crouch/đi/chạy dùng heal hợp lệ tự dừng. Authority snapshot stop ID/motion, query hit/action/recovery dùng pose dừng, owner xác nhận stop token; không reset stamina/cooldown/ball30.
- Heal2,5/+1HP/max3; held W/A/S/D/Shift phải release/fresh mới hủy, không auto run sau completion; reset device lúc input inactive không mở fence. Fresh movement/jump/dash/charge/action/hit hủy progress0/giữ bình. Hit/lethal/round terminal trước completion, pause/countdown freeze.
- G+Q/E fresh edge bỏ một item đúng ô, không dùng đồng thời/không dồn ô; authority đặt khoảng1m theo aim và tìm floor hợp lệ sân mình (bounded24), reject/full giữ item/action và hiện lý do HUD. Success hủy heal/preview dùng item đó; pending glove buff không thể bỏ.
- Item ID/lifetime đi theo pickup/drop. Native spawn30; first drop cap remaining xuống tối đa15, không tăng phần còn dưới15; subsequent drop giữ remaining. Kho không giảm budget/auto expire, floor dùng deadline gameplay.
- Cap3/side gồm spawn+dropped (6 slots), spawn đầu20/mỗi20 độc lập từng side, expiry trước cap. Atomic inventory/drop, scope+duplicate ledger, round/rematch cleanup và schedule20.
- Glue grounded jump lock/airborne completes/slow50/dash clip vẫn giữ; găng full0,5/min15,6-max28,6/damage1/cutoff8 giữ code. Không sửa routing F, luật M1/M2/M3/M4a/package/Cloud/billing/Git.

## Đã kiểm tra

- Build cuối compile/validate/M4b+M4a/pure regression/build PASS: `Logs/M4b-dropheal-build-complete.log`.
- Full offline/native PhysX/NGO loopback M0–M4b PASS/exit0: `Logs/M4b-dropheal-offline-final-lifetime.log`; focus fence pure test bổ sung trong build cuối.
- Ba Cloud thật scripted Editor batch + Windows headless hai Auth profile cùng máy, hai role PASS/exit0/0: `M4bDropHealCloud-actions`, `M4bDropHealCloud-recovery`, `M4bDropHealCloud-spawn20`.
- Actions: moving heal stop/ACK/cancel, Q drop giữ E, duplicate/no copy, production F, redrop13,489/13,363, full3 reject, expiry/round reset.
- Recovery: Editor authority TEST retry6s/Windows takeover, heal còn2,256/2,366 và stop/item/ball/body/loop snapshot giữ chính xác, deadline15 gốc/ACK/countdown3 rồi +1HP. Spawn thực game20,020/20,088; boosted shot/F/body/reset regression PASS.
- Hai ca native remaining<15 và inactive focus reset bổ sung cuối kiểm tra offline; Cloud trên chạy trước hai edge patches, không gọi các edge đó online PASS.
- Bàn giao367 file/hash, source/scene/config khớp build: `M4b-dropheal-delivery-manifest.json`, `M4b-dropheal-source-config-validation.json`. Startup log `M4b-dropheal-startup-complete.log`.
- Bằng chứng/timeline/checklist: `docs/m4b-testing.md`, `Logs/M4b-dropheal-evidence-index.json`.

## Cần người dùng thử

GUI thật một màn hình: W+Shift/Q-E heal tự dừng và release/fresh cancel, hold qua completion/focus/menu không auto run; G+Q/E từng ô/giữ không repeat, full floor/reject HUD, drop active heal/preview; F pickup-redrop/native gần expiry, spawn20/expiry/cap3; hit sát heal completion; recovery/round/room callbacks.
Cloud mới recovery theo chiều Editor authority; Windows authority, utility recovery giữa ragdoll, ngắt lại countdown/timeout/phòng mới bằng GUI, real network loss/kill/two machines/networks/RTT injection chưa kiểm chứng.
Archive `Builds/M4bPriorityCheckpoint`, validation `F:\Dodge&Dislodge\_M3Validation` và log cũ được giữ. Chưa shrink/clone/flash/art/hoạt ảnh chuyển bóng.
