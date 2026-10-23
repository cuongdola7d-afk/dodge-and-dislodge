# Dodge & Dislodge — trạng thái hiện hành

Cập nhật: 2026-10-24.

## Gameplay đang dùng

- Unity `6000.6.5f1`, URP `17.6.0`.
- Scene chơi thử: `Dodge&Dislodge/Assets/Scenes/M6bFrontend.unity`.
- Player: `Dodge&Dislodge/Assets/M1/M1Player.prefab` với `M1CharacterVisual` và một PlayableGraph. Gameplay không dùng root motion.
- Model nam: `Assets/Art/Characters/RoundAthleteMale/DD_Male_Crouch_Model_v011.fbx`.
- Model nữ: `Assets/Art/Characters/RoundAthleteFemale/DD_Female_Model_v002.fbx`.
- Bóng: Cherry dodgeball v001; visual không có collider/Rigidbody riêng.
- Material/ánh sáng nam: ToyLook v001. Chớp mắt, idle nhẹ, ánh nhìn và mắt choáng nằm ở lớp presentation.
- Ragdoll hiện hành: Male Ragdoll Visual v002; luật vật lý dùng chung hiện có.

## Animation hiện hành

Các FBX runtime được gom dưới `Assets/Art/Characters/Shared/Animations/`:

- `Idle`: FreeIdle v016.
- `Locomotion`: Walk v012, Run v016 cho tay không và Run v015 khi cầm bóng.
- `Crouch`: pose-space v011 và bốn hướng crouch v012.
- `Throw`: NeutralToThrowReady và Throw LOW/HIGH v013. NeutralToThrowReady chỉ đi vào tư thế chuẩn bị; chưa phải clip nhả bóng hoàn chỉnh.
- `Jump_Dash`: Jump và bốn hướng dash v012.

Walk giữ nguyên bản đã duyệt. Run v016 có tay gập chủ động, khép bên thân. Idle v016 thả tay xuống. Grip/charge dùng Run v015 để giữ pose cầm bóng đã duyệt. Nam và nữ dùng cùng các clip khi tương thích.

Nguồn chỉnh sửa giữ tại `F:\Dodge&Dislodge\DodgeDislodge_Art\Blender`:

- `DD_RoundAthlete_Male_Rig_v016_RunIdleArms.blend`
- `DD_RoundAthlete_Female_Rig_v002.blend`
- `DD_Dodgeball_Cherry_v001.blend`

Các export cần thiết được giữ tại `F:\Dodge&Dislodge\DodgeDislodge_Art\Exports`. Không xóa Action trong các file Blender chỉ vì chưa export.

## Cách chạy

Build giữ lại: `Dodge&Dislodge/Builds/M6bWindows_20261024_RunArms_v003`.

- Nam: chạy `Play_Male_RunIdleArms.cmd`.
- Có thể truyền các cờ test hiện có sau launcher; không coi loopback là kiểm tra online hai máy.
- Build dùng scene `M6bFrontend` và phản ánh asset/prefab RunArms v003 trước lần dọn này.

## Video hiện hành

Thư mục chuẩn: `F:\Dodge&Dislodge\DodgeDislodge_Art\Previews\Current\Gameplay`.

Hiện chưa có video camera gameplay, tốc độ thật, chỉ chứa đúng phiên bản hiện hành. Các clip v003 hiện có là so sánh trước/sau hoặc clip chậm/góc chẩn đoán nên đã được dọn, không đổi tên thành video hiện hành. Lần quay tiếp theo chỉ giữ một video gameplay tốc độ thật cho mỗi nội dung cần minh họa.

## Quy ước đã chốt và vấn đề còn mở

- Root gameplay ở chân; collider đứng cao `1,8 m`, crouch `0,8 m`. Cosmetic không tham gia hitbox.
- HIGH/LOW, damage, authority, snapshot và ragdoll giữ theo source hiện hành. Crouch không được miễn HIGH; bóng gây hit khi chạm capsule và thỏa điều kiện damage.
- Khoảng lệch hình ảnh từ điểm cầm sang điểm phóng của ThrowFlow đang được tạm chấp nhận.
- Chưa xác minh bản hiện hành online trên hai máy. Scripted input và NGO/UTP loopback không thay thế bước đó.
- Run/idle v003 đã qua kiểm tra scripted Play Mode và geometry, nhưng cảm giác chuyển động vẫn cần người dùng duyệt bằng gameplay thực.
- Từ nay mặc định chỉ quay camera gameplay ở tốc độ thật. Góc chẩn đoán, slow motion và ảnh kiểm tra phải được xóa sau khi lỗi được xử lý.
- Chỉ tạo build khi người dùng yêu cầu hoặc nhiệm vụ bắt buộc cần build. Cập nhật file này thay vì tạo thêm báo cáo bàn giao theo từng prompt.
