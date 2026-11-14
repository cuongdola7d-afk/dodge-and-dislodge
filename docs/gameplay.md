# Gameplay: phím, di chuyển, vật phẩm, co sân

Đường dẫn code tính từ `Dodge&Dislodge/Assets/`. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.
Asset tham số mà scene `M6bFrontend` dùng nằm ở `M4c/` và `M4b/` (không phải `M1/` hay `M0d/` cùng tên).

## Luật chung [docs]

1v1, mỗi người một nửa sân. 3 HP, hit hợp lệ trừ 1. Tối đa 5 hiệp, thắng 3. Hồi máu chỉ qua vật phẩm. Hitbox là capsule; cosmetic không tham gia va chạm. Crouch không miễn ném HIGH.

## Phím (nguồn duy nhất là code, không phải `InputSystem_Actions.inputactions`)

| Hành động | Phím | Nguồn [code] |
|---|---|---|
| Di chuyển | W A S D (chiếu theo camera) | `Scripts/M1/M1Movement.cs:22` |
| Chạy nhanh | Shift | `M1Movement.cs:22,141` |
| Cúi | Ctrl | `M1Movement.cs:153` |
| Nhảy | Space | `M1Movement.cs:154` |
| **Dash** | **C** | `Scripts/M1/M1CameraControls.cs:5` |
| Ném LOW / HIGH | Chuột trái / phải | `Scripts/M2/M2Prototype.cs:40-44` |
| Hủy charge | R | `M2Prototype.cs:62` |
| Nhặt | F | `M2Prototype.cs:78` |
| Dùng vật phẩm ô 1 / 2 | Q / E | `Scripts/M4b/M4bPrototype.cs:65` |
| Bỏ vật phẩm | giữ G + Q/E | `M4bPrototype.cs:51` |
| Ngắm keo: xác nhận / hủy | Chuột trái / phải | `M4bPrototype.cs:70-71` |

`InputSystem_Actions.inputactions` là template Unity, không được code dùng (binding khác: Crouch=C, Interact=E…). Esc mở menu; mở menu chặn input nên cũng hủy preview keo (không có xử lý Esc riêng). [code]

## Di chuyển — `M4c/MovementSettings.asset` [code]

| Tham số | Giá trị |
|---|---|
| Walk / Sprint / Crouch(charge) | 4,5 / 7 / 2,2 m/s |
| Tăng tốc / phanh mặt đất | 0,10 / 0,055 s |
| Tăng tốc / phanh trên không (air control v001) | 0,04 / 0,03 s |
| Quay mặt đất / trên không | 1080 / 2400 °/s |
| Nhảy | cao 1,4 m, 0,58 s |
| Capsule | đứng 1,8 m, cúi 0,8 m, bán kính 0,35 m |

Crouch có 4 trạng thái (Standing / EnteringCrouch / Crouched / ExitingCrouch), chung progress cho collider và pose (`Scripts/M1/M1CrouchState.cs`). Crouch chặn sprint/dash. [code: file; docs: luật]
Lỗi thời trong archive: dòng 769 ghi air acceleration ≈0,10 s — sai, thực tế 0,04 s.

## Co sân — `M4c/ShrinkSettings.asset` (mặc định trong `Scripts/M4c/M4cSettings.cs:6-7`) [code]

| Mốc | 60 s | 90 s | 120 s | 150 s | 180 s |
|---|---|---|---|---|---|
| Vùng an toàn còn | 80% | 60% | 40% | 20% | 0% (loại cả hai) |

Cảnh báo 3 s trước mỗi mốc; damage mỗi 1 s trong vùng nguy hiểm. Tường/sàn vật lý không di chuyển. Khi mất HP do vùng nguy hiểm, nhân vật nháy đỏ 0,18 s (`Scripts/M1/M1CharacterVisual.cs:22-23`, `M1/M1ShrinkDamageFlash.cs`), đọc từ snapshot, không suy từ HP. [code]

## Vật phẩm — `M4b/UtilitySettings.asset` [code]

| Tham số | Giá trị |
|---|---|
| Sinh / tồn tại | mỗi 20 s; tồn tại 30 / 15 s |
| Nhặt | tầm 1,2 m; bán kính vật phẩm 0,25; cách mép 0,8 |
| Tối đa | 3 trên sân (`Scripts/M4b/M4bSnapshot.cs:138`) |
| **Heal** v002 | 2,5 s; hủy khi có input di chuyển mới; bị hit vẫn giữ luật hiện hành |
| **Glue** v001 | vũng 2 m, 5 s, tốc độ ×0,5; nhả 0,18 s (`M4bSettings.cs:11-12`, quỹ đạo `M4bGlueTrajectory.cs`) |
| **Glove** | ném ×1,3, 0,5 s; găng `GloveWorn_v002` |
| **Fireball** v003 | dài 2,7, rộng 1,65, 12 tàn lửa; bay 27, dừng 0,01 / 0,12 s (mặc định `Scripts/M0d/M0dBallSettings.cs:16-17`) |
| Hiệu ứng trên sân v001 | `Scripts/M4b/M4bGroundItemEffect.cs:10-12,90-92` (nhấp nhô 0,03 / 1,8 s, quay 1 vòng / 3,5 s) |

Tốc độ bóng 12–22 (`BallLoopSettings.asset`). Bóng của scene: `M4c/BallSettings.asset` — archive dòng 703 ghi `M0d/BallSettings.asset` là sai.
