# Đồ họa: Low/High, ánh sáng, khán giả, sân

Đường dẫn code tính từ `Dodge&Dislodge/Assets/`. **[code]** = đã đối chiếu 2026-11-14 · **[docs]** = theo ghi chép cũ.
**Chỉ sửa khi được yêu cầu:** camera, màu sân, ánh sáng, vật liệu và model nhân vật chỉ được sửa khi người dùng ra lệnh rõ ràng cho đúng việc đó; không tự ý sửa, kể cả khi thấy lỗi (chỉ báo cáo). Xem [CURRENT.md](CURRENT.md#hình-ảnh-chỉ-sửa-khi-được-yêu-cầu).

## Chất lượng Low / High

- Bộ điều khiển: `Scripts/M6b/M6bGraphics.cs`. Lựa chọn lưu trong setting `dd.m6b.graphics`, đổi trong Settings (menu chính hoặc Esc trong trận). [code]
- Cờ dòng lệnh: `-dd-quality low|high`; `-dd-graphics-look refined|previous` (`M6bGraphics.cs:53-54`, `:86`). [code]
- High pipeline: MSAA 4×, shadow atlas 4096, khoảng cách 110 m, 4 cascade (0,5 / 0,7 / 0,86). Low dùng `Gym_PC_RPAsset`. [code: High; docs: tên Low]

## Hai lớp profile — dễ nhầm

| Profile | Nạp từ | Khi nào dùng | Ánh sáng (key / shadow) |
|---|---|---|---|
| **Refinement (Lookdev v002)** — mặc định | `Resources/GraphicsRefinement.asset` (`Enabled: 1`) → `Art/Graphics/Lookdev_v002/{Low,High}_Daylight.asset` | luôn, trừ khi `-dd-graphics-look previous` | Low 2,3 / 0,42 · High 2,3 / 0,5, màu key (1; 0,94; 0,85) |
| Profile Low/High v001 | `Resources/M6bGraphicsProfile.asset` → `Art/Graphics/LowHigh_v001/High_Daylight.asset` | chỉ với `-dd-graphics-look previous` | High 1,9 / 0,5 |

Nguồn: `M6bGraphics.cs:47-54,103-111` [code]. Refinement còn thay material, grading Volume (`HighGrading/LowGrading`), đèn "sky fill" và reflection phòng.
**Lỗi thời trong archive:** dòng 594 (1,4 / 0,32) và 781-787 (High 1,50 / 0,48, "không có Volume") không còn đúng.

## Sân — SchoolGym v003, kích thước v002

- Phòng `RoomWalls_v002.asset`: 34,28 × 29,1 m; vị trí spawn theo tỉ lệ 0,4167 / 0,5. `M1ArenaLayout.cs:29` chỉ ghi đè rộng/sâu sân, không đổi mốc co sân. [code]
- Asset sân: `Art/Arena/SchoolGym/Revision_v003/`. Scene rollback `M6bFrontend_v002_Rollback.unity` trong đó là bản cũ (protocol 2), không build. [code]

## Khán giả — Crowd v001

- `Scripts/M1/M1Crowd.cs`, cài từ `M1ArenaLayout.cs:41`; object "Seated crowd - shared local animation". 96 ghế, mesh `SeatedCrowd.asset`, animation local (không qua mạng), 30 Hz. [code]
- Tham số: `Resources/GymCrowdProfile.asset`. [code]

## Ánh sáng nhân vật

`M1ToyLook.SetPresentationLighting` nhận lighting từ profile đang bật. Menu Editor `Dodge & Dislodge/Art Trial/Toy materials and lighting` hoặc `-dd-male-look toy` cho chế độ thử. [code: hàm; docs: menu]
