# Dodge & Dislodge — Bản thiết kế gameplay nháp
Ngày cập nhật: 11/10/2026 · Phiên bản: 0.34

Tài liệu ghi lại quyết định từ cuộc trao đổi hiện tại. Chưa phải đặc tả đủ để triển khai toàn bộ game. Không coi phần “Đề xuất” hoặc “Cần chốt” là yêu cầu đã được người dùng duyệt.

## I. Quy ước trạng thái
- **Đã chốt:** người dùng trực tiếp lựa chọn hoặc xác nhận.
- **Đề xuất:** phương án trợ lý đưa ra, đang chờ xác nhận.
- **Cần thử:** thông số hoặc cảm giác cần kiểm chứng bằng prototype.
- **Cần chốt:** còn thiếu quyết định để mô tả hành vi rõ ràng.

## II. Bối cảnh dự án
- Tên: Dodge & Dislodge.
- Game 3D cho PC Windows.
- Người dùng phát triển một mình, khoảng 5–10 giờ/tuần; biết lập trình và một chút Unity 2D/C#; chưa có kinh nghiệm modeling 3D.
- Công cụ đã chọn: Unity 6.6, VS Code, Codex, Blender. Người dùng đã xác nhận setup xong.
- Mục tiêu ban đầu: trận online phòng riêng. Ghép trận người lạ là hướng phát triển sau.
- Ý tưởng dài hạn: đối đầu theo đội, phối hợp đồng đội và sử dụng utilities.
- Bản gameplay đầu tiên là 1v1; mở rộng 2v2 và 3v3 sau.

## III. Các quyết định gameplay đã chốt
| Hạng mục | Quyết định |
|---|---|
| Góc nhìn | Camera cố định từ trên cao, nhìn toàn bộ sân |
| Bộ di chuyển bản đầu | Có sprint, crouch, jump và dash |
| Sprint | Tiêu hao stamina; ngừng sprint thì hồi dần |
| Dash | Không có miễn sát thương; phải đổi vị trí để né |
| Trạng thái được ném | Đứng yên, đi bộ, crouch; không ném khi sprint, jump hoặc dash |
| Không gian chơi | Hai bên ở hai nửa sân; không được vượt vạch giữa |
| Bị bóng ném trúng hợp lệ | Mất 1 máu và ragdoll theo lực bóng. Còn HP thì trở lại với HP còn lại sau khoảng 4–5 giây, kể cả bị hất khỏi sân; 0 HP thì bị loại, chỉ trở lại hiệp sau |
| Sát thương bóng | Mỗi lần trúng hợp lệ gây 1 điểm máu; tích lực không tăng sát thương |
| Máu đầu hiệp | Mỗi người có 3 điểm máu |
| Bắt bóng | Không có cơ chế bắt bóng đối phương; phòng thủ bằng né và các cơ chế hỗ trợ |
| Số bóng ban đầu | Một bóng có giới hạn trên sân, cần nhặt |
| Bóng đầu hiệp | Ngẫu nhiên bên nhận hiệp 1; luân phiên qua từng hiệp, gồm hiệp hòa |
| Bóng chạm sân/tường | Tường phản xạ vận tốc và giữ sát thương; sau tiếp xúc sàn thực tế giảm tốc dần, chỉ mất sát thương khi độ lớn vận tốc ≤ 8 m/s (ngưỡng chỉnh được). Bóng tự do tiếp tục lăn |
| Cách ném | Sệt xuất phát với tâm cao 0,45 m, bổng 1,6 m; hướng ném ngang theo chuột, có chuyển động rơi từ lúc ném để tiếp xúc sàn. Không giữ độ cao cố định; bật tường không tự đổi chế độ bay/sát thương |
| Tích lực | Giữ để tích lực rồi thả; cả hai kiểu ném; chỉ tăng tốc độ bóng |
| Luật né theo loại bóng | Crouch né bổng, jump né sệt; đứng bình thường có thể trúng cả hai loại |
| Nhặt bóng | F trong1,2m, đúng bên nhận; tối đa15 giây gameplay khi Free nhặt được, không reset do lăn/menu/F sai |
| Lượt bóng | Một cú ném hợp lệ mỗi lượt; nhặt thành công kết thúc hạn nhặt15 rồi mở30 giây chuẩn bị. Ném hợp lệ, hết30 chưa ném hoặc hết15 chưa nhặt chuyển quyền một lần |
| Cảnh báo giữ bóng | 10 giây cuối hiện đồng hồ đếm ngược trên đầu người kiểm soát |
| Nguồn utilities | Nhặt những món xuất hiện trên sân |
| Utilities bản đầu | Găng trợ lực, glue bomb và hồi phục; clone/flash để giai đoạn sau |
| Găng trợ lực | Bấm dùng để cường hóa lần ném tiếp theo: tăng tốc độ bóng và tích lực nhanh hơn |
| Glue | Vùng tròn; bấm dùng mở vùng chọn có chuột làm tâm, bấm chuột đặt; chỉ tâm phải trên phần vùng an toàn sân đối phương, vùng được lấn vạch/mép; giảm tốc đi bộ/sprint, cấm dash và khóa bắt đầu jump khi grounded, ảnh hưởng mọi người |
| Kho utility | Tối đa hai món; cho phép hai món cùng loại, mỗi món dùng riêng một lần; khi đầy không nhặt thêm đến khi dùng hoặc bỏ một món |
| Xuất hiện utilities | Hai bên cùng lịch; đợt đầu 20 giây, mỗi 20 giây sinh 1 món/bên; loại/vị trí độc lập, ba loại xác suất bằng nhau; tối đa 3 món dưới sân/bên, tính chung spawn và đồ bỏ |
| Nhận biết utilities | Thấy rõ loại món nằm trên sân trước khi nhặt |
| Utility hồi phục | Bấm dùng để đứng yên và hồi 1 điểm, tối đa 3; di chuyển hoặc trúng bóng reset về 0 và dừng hồi, giữ món; phải bấm dùng lại để bắt đầu lại |
| Hồi máu trong hiệp | Chỉ bằng nhặt và dùng utility hồi phục |
| Vùng nguy hiểm | Năm mốc, full floor24 ×16 giữ nguyên; safe80/60/40/20/0%; zone1HP/tối thiểu1s, jump vẫn chịu, M3 protected ngoại lệ, cuối180 batch hòa |
| Hiệp hòa | Vẫn tính vào giới hạn năm hiệp |
| Thắng trận | Thắng ba hiệp thì thắng trận; nếu hết năm hiệp, ai có nhiều hiệp thắng hơn thắng; bằng nhau hòa trận |

Bộ di chuyển, các mốc thử và các luật tương tác trong bảng rà cuối đã được duyệt cho prototype. Art, cảm giác vật lý/animation và thiết kế online vẫn cần hoàn thiện.

## IV. Luật kết quả trận — đã chốt
1. Một trận có tối đa năm hiệp thực tế, bao gồm hiệp hòa.
2. Một người đạt ba hiệp thắng thì trận kết thúc ngay.
3. Hiệp hòa không cộng hiệp thắng cho bên nào nhưng vẫn tăng số hiệp đã chơi.
4. Sau hiệp thứ năm, nếu chưa ai đạt ba hiệp thắng, so tổng số hiệp thắng.
5. Số hiệp thắng bằng nhau thì trận hòa; không tự thêm hiệp phụ.
6. Việc cả hai bị loại ở lần shrink cuối được tính là hiệp hòa.

| Ví dụ | Kết quả |
|---|---|
| Thắng A, thắng A, thắng A | A thắng 3–0; kết thúc sau ba hiệp |
| Thắng A, hòa, thắng B, hòa, thắng A | A thắng 2–1 sau năm hiệp |
| Thắng A, thắng B, hòa, hòa, hòa | Trận hòa 1–1 sau năm hiệp |
| Năm hiệp đều hòa | Trận hòa 0–0 |

Đã chốt cho prototype: hai bên bị loại cùng bước xử lý thì hòa hiệp; sự kiện cùng lúc xét bóng trúng → shrink/sát thương vùng → hồi máu và dừng khi hiệp kết thúc. Người thoát phòng hoặc mất kết nối cần thiết kế ở mục XVII.

## V. Bóng — luật đã chốt cho prototype
### 1. Ném và tích lực
- Hai kiểu ném ngang: tâm bóng sệt cao 0,45 m, bổng cao 1,6 m tại lúc xuất phát; đường kính 0,3 m. Bóng rơi dưới trọng lực từ lúc ném, không giữ độ cao cố định. Crouch/jump và cửa sổ né theo độ cao cần kiểm chứng lại với quỹ đạo này khi triển khai hitbox tương ứng.
- Giữ chuột trái/phải để tích, thả để ném sệt/bổng. R hủy tích, giữ bóng. Tích đầy không tự ném, hướng ngắm cập nhật theo chuột và lấy lúc thả.
- Chỉ tích/ném khi đứng yên, đi bộ hoặc crouch. Sprint/jump/dash hủy tích và giữ bóng; thả nút cũ sau đó không tự ném. Chỉ một kiểu tích hoạt động tại một thời điểm.
- Tích đầy 1 giây, tốc độ 12–22 m/s; găng tích đầy 0,5 giây và tăng tốc 30%. Sát thương luôn 1 HP, không có sát thương vùng. Đường nội suy và cảm giác lực cần thử.
### 2. Va chạm và nhặt
- Bóng đang tấn công chỉ gây sát thương đối phương trong bản 1v1, bỏ qua người ném. Quét liên tục theo collider M1 thực tế; hit hợp lệ trừ đúng1HP, phản xạ thành phần vận tốc theo pháp tuyến va chạm rồi tiêu thụ damage, bóng tiếp tục rơi/lăn/nảy. Prototype giữ phản ứng hiện có: hệ số0,45 (cùng snapshot restitution sàn), không thêm lực từ người hoặc tăng năng lượng; tốc độ sau phản xạ không vượt trước hit.
- Bóng Free không tương tác với capsule: walk/sprint/crouch/jump/dash hoặc di chuyển collider trực tiếp không đẩy, kẹp, mang hay làm lệch vận tốc. Free giữ gravity/drag/sàn/tường; không ngủ ngay khi mất damage. Chỉ F hợp lệ mới lấy bóng. Cú hit Attack vẫn xử lý riêng một lần kể cả sau khi vừa chuyển Free; các contact capsule về sau bị bỏ qua, gồm contact dự đoán lúc Attack nhưng đã hết damage trước thời điểm chạm.
- Chạm tường phản xạ vận tốc, vẫn còn sát thương cho cả sệt/bổng; không coi tường là sàn và không chuyển sang rơi chỉ vì bật tường.
- Chỉ tiếp xúc hình học thực tế với sàn mới ghi nhận **đã chạm sàn**. Sau đó giảm tốc dần; chỉ khi độ lớn vận tốc hiện tại ≤ ngưỡng mặc định **8 m/s** mới tiêu thụ sát thương. Đã chạm sàn nhưng còn nhanh hơn ngưỡng vẫn gây sát thương; chưa từng chạm sàn thì tốc độ thấp vẫn có sát thương.
- Sát thương đã tiêu thụ vì hit hoặc ngưỡng không tự phục hồi khi bật tường, bật lên hoặc tăng tốc. Chỉ lần nhặt và ném mới kích hoạt lại; không có sát thương theo tốc độ. Không nhặt bóng còn sát thương; bóng tự do còn lăn vẫn nhặt được, không ép dừng ngay.
- M0d thử nghiệm: ngưỡng 8 m/s và hệ số giảm tốc sau sàn 0,8/giây chỉnh trong `Assets/M0d/BallSettings.asset`. Dùng giảm tốc hàm mũ trên toàn vận tốc sau tiếp xúc sàn (kể cả lúc nảy lên), trọng lực 9,81 m/s², hệ số nảy sàn 0,45 và tường 1. Các thông số được chụp theo lần ném để đổi authority giữ cùng luật. Đây là mặc định cần chơi thử, chưa có nhặt bóng trong M0d.
- F nhặt bóng Free trong1,2m, chỉ bên có quyền nhận được nhặt, kể cả đúng vạch giữa; không nhặt bóng còn sát thương. Vật khác theo luật riêng của module utilities.
- Ưu tiên bóng khi tay trống, rồi utility gần nhất có thể nhặt. Kho đầy không tự đổi/tiêu hao món.
- Phản ứng ragdoll và cơ thể được bảo vệ theo mục XVI. Luật đồng đội ở 2v2/3v3 thiết kế sau.
### 3. Lượt bóng và thu hồi — thay thế luật cũ, 10/10/2026
- Mỗi lượt chỉ một cú ném được authority chấp nhận. Quyền nhận thuộc bên phân bóng đầu hiệp, rồi được lưu riêng theo slot Authentication ID; không suy từ vị trí hoặc người ném gần nhất.
- Bên có quyền nhận tự đến gần bóng Free và bấm F. Có **15 giây gameplay** để nhặt từ khi Free nằm hợp lệ trong sân bên nhận (kể cả bóng đầu hiệp khi Playing). Không yêu cầu người đã vào tầm để bắt đầu hạn; bóng đang lăn cũng tính. Mặc định `PickupSeconds=15`, chỉnh Inspector tại `Assets/M2/BallLoopSettings.asset`.
- Attack/damage, Free sai sân, ngoài vùng hoặc đang chờ dừng/chuyển2 chưa mở hạn nhặt mới. Khi một hạn đã mở mà bóng tạm không nhặt được, giữ phần còn lại và tạm dừng; cùng bên lại nhận được bóng thì tiếp tục phần đó, không cấp lại15. Authority tính các đoạn đường quét còn hợp lệ và mốc rời/vào vùng.
- Hết15 chưa nhặt: mất quyền nhận, chuyển quyền và Turn/Transfers đúng một lần, đặt Free không damage ở safe point người còn lại; khi sẵn sàng, bên mới có15 mới. Tăng generation để request F/throw cũ không tác dụng. Nhặt thành công kết thúc hạn15 và mới bắt đầu30 giây chuẩn bị; 10 giây cuối chuẩn bị hiện cảnh báo trên đầu. Menu, người di chuyển, Free lăn, F sai/lặp không reset cả hai hạn.
- Tích lực, R hoặc movement/menu/focus hủy tích không tiêu thụ lượt và không reset hạn chuẩn bị.
- Ném hợp lệ kết thúc lượt ngay, chuyển quyền nhận sang đối phương dù trúng, trượt hoặc ném vào sân mình. Người vừa ném không được nhặt lại để ném tiếp. Ném bị từ chối không tiêu thụ lượt; request cũ/lặp không tạo cú ném mới.
- Bóng qua vạch hoặc bật qua lại không đổi quyền nhận. Bóng còn sát thương ở sân người ném vẫn mô phỏng đường bay/nảy/sweep bình thường, không đưa sang đối phương chỉ vì vị trí đó.
- Khi mất sát thương, bóng Free tiếp tục lăn/nảy và giảm tốc. Ở sân bên nhận, giữ vị trí/vận tốc thực tế và cho họ tự F khi đủ tầm, kể cả đang lăn; không thêm thời gian chờ.
- Free ở sân người vừa ném (sai nửa sân bên nhận) phải dừng ổn định trên sàn rồi nằm yên liên tục **2 giây gameplay** mới chuyển về điểm nhặt an toàn của bên nhận. Free từ sân bên nhận lăn trở lại cũng áp dụng cùng luật. Không chuyển chỉ vì chạm sàn hoặc tiêu thụ sát thương.
- Mặc định ngưỡng dừng **0,1 m/s** (độ lớn vận tốc), chỉnh `RetrievalStopSpeed` trong `Assets/M2/BallLoopSettings.asset`; thời gian `RetrievalWaitSeconds` mặc định2. Authority cần cờ supported/grounded từ mô phỏng và sphere nằm sát sàn, không lấy đỉnh quỹ đạo làm trạng thái dừng. Khi đủ điều kiện ở sai nửa sân, đưa vận tốc rất nhỏ về0 để ngủ trên sàn, bắt đầu deadline trên simulation cursor. Bóng đúng sân bên nhận không bị ép dừng.
- Chuyển động trở lại do vật lý sàn/tường hoặc tác động môi trường, rời sàn hoặc không còn nằm ổn định ở sai nửa sân hủy/reset chờ. Người chơi không thể đẩy Free để hủy chờ. Chỉ2 giây nằm yên liên tục mới chuyển. Người vừa ném không F lại được trong lúc lăn/chờ; chuyển vị trí không đổi quyền nhận thêm lần nữa.
- Bóng đúng vạch giữa chỉ bên có quyền nhận được nhặt nếu đủ tầm; dùng dung sai hình học ±1 mm. Không còn hai bên tranh nhặt tại center.
- Free nằm hợp lệ trong sân bên nhận giữ vật lý cho họ tự F trong hạn15. Không có Free8 hoặc đổi quyền theo vị trí. Chỉ hết hạn15 mới đổi quyền; timer nhặt là ngân sách của bên nhận hiện tại, không phải tuổi Free.
- Ngoài vùng chơi liên tục 1 giây: thu hồi Free không sát thương về bên đang có quyền nhận, không đổi bên. Đây là fallback ngoài vùng; không phải thu hồi Attack chỉ vì bật về sân người ném. Theo dõi thời gian liên tục, trở lại vùng chơi xóa mốc ngoài vùng.
- Hết 30 giây chưa ném: đổi quyền nhận đúng một lần, đưa Free không sát thương về phía đối phương, xóa holder/preparation, tăng generation để hủy charge và request release cũ. 30 giây mới chỉ bắt đầu sau F của bên nhận mới.
- Không reset HP, điểm, stamina, cooldown hoặc đồng hồ trận khi đổi lượt/thu hồi. Pause/countdown dừng hạn nhặt, chuẩn bị, timer ngoài vùng, chờ chuyển và vật lý. Timeout chuẩn bị30 và ngoài vùng1 vẫn thu hồi ngay khi hết hạn, không yêu cầu dừng/chờ2; không có Free8.
- Một authority quyết định nhặt/ném/hit/transfer/timeout/retrieval. Receiver, holder/Auth, lượt, shot ID, preparation deadline, pickup-window-started/running/deadline/remaining/config, cờ chờ chuyển/vị trí nằm yên/deadline và thông số dừng/chờ nằm trong MatchState snapshot. Remaining chờ chuyển = deadline − simulation cursor đã publish, không dùng realtime hoặc timestamp input chạy trước vật lý. Takeover/reconnect tiếp tục phần còn lại; không reset2, chuyển sớm hoặc chuyển hai lần. MatchEnd/Leave/phòng mới vô hiệu hóa chờ cũ.
- Điểm nhặt an toàn trên vùng an toàn; mốc cách vạch 4 m được clamp theo vùng hiện tại. Chưa triển khai shrink trong M2.

## VI. Di chuyển — đã chốt cho prototype
| Cơ chế | Luật và mốc thử |
|---|---|
| Đi bộ | WASD, 4,5 m/s; chuột nhắm |
| Sprint | Giữ Shift, 7 m/s; đủ chạy 3 giây, hồi đầy 6 giây, bắt đầu hồi sau 1 giây không sprint |
| Crouch | Giữ Ctrl, 2,2 m/s; hitbox cao 0,8 m; được tích/ném |
| Jump | Space; chân lên cao nhất 1,4 m, chu kỳ khoảng 1 giây; không nhảy kép, không ném trên không |
| Dash | Alt; hướng WASD hoặc hướng ngắm khi không có input di chuyển; 2,5 m/0,15 giây; bắt đầu trên sàn, hồi chiêu 3 giây, không bất tử |
- Không có miễn sát thương toàn bộ do crouch/jump: né phụ thuộc đường bóng và hitbox. Cần thử cửa sổ né.
- Camera cố định nhìn toàn sân trái/phải, nghiêng khoảng 60° so với sàn; giữ khung khi shrink.
- Gia tốc, xoay nhân vật và chuyển animation là các chi tiết cần thử/thiết kế kỹ thuật, không đổi các luật đã duyệt.

## VII. Utilities — luật bản đầu đã chốt cho prototype
### 1. Kho và xuất hiện
- Hai ô Q/E; duplicates được phép; mỗi món một lần. Đầy kho không nhặt thêm, không đổi trực tiếp lấy món dưới sân.
- Thấy rõ loại món trước khi nhặt. Găng/glue/hồi phục là bộ bản đầu; clone/flash để sau.
- Đợt đầu 20 giây, rồi mỗi 20 giây: một món mỗi bên; ba loại xác suất bằng nhau, loại/vị trí random độc lập.
- Tối đa ba món dưới sân mỗi bên, tính chung tự spawn và bỏ từ inventory. Đồ tự spawn lifetime30 gameplay. Xóa hết hạn trước khi xét cap/spawn/drop; bên đủ ba bỏ qua riêng bên đó.
- Chỉ sinh trên phần sân còn tồn tại, không chồng vật/người; không sinh khi chuẩn bị hoặc hiệp đã kết thúc.
### 2. Găng
- Bấm dùng tiêu hao món và giải phóng ô, cường hóa lần ném tiếp theo: tốc độ +30%, tích đầy 0,5 giây.
- Hiệu ứng giữ đến lần ném tiếp theo hoặc hết hiệp; hủy tích không làm mất hiệu ứng.
- Không cộng dồn găng; đang có hiệu ứng chờ thì không dùng găng thứ hai, giữ món. Dùng trước khi tích lực.
- Đề xuất thu hồi bóng không làm mất buff; HUD/VFX thể hiện buff chờ. Các chi tiết này chưa riêng được duyệt trong bảng cuối.
### 3. Glue
- Vùng tròn bán kính 2 m, tồn tại 5 giây. Q/E mở chọn theo tâm chuột; trái đặt, phải/Esc hủy. Đặt hợp lệ mới tiêu hao.
- Chỉ tâm cần nằm trên vùng an toàn sân đối phương; vùng có thể lấn vạch/mép, ảnh hưởng mọi người kể cả người dùng/đồng đội.
- Được di chuyển khi chọn. Đề xuất trạng thái chọn chặn thao tác ném bóng bằng chuột và báo màu khi tâm không hợp lệ; không tiêu hao nếu chưa đặt hợp lệ.
- Không gây sát thương; giảm 50% tốc đi bộ/sprint/crouch, cấm dash và khóa bắt đầu jump khi grounded trong vùng. Cú jump đã bắt đầu ngoài vùng vẫn hoàn thành; đáp xuống vùng mới khóa jump. Ra khỏi vùng/vùng hết hạn trả điều khiển, không lưu khóa vĩnh viễn.
- Dash vào keo bị dừng, không hoàn hồi chiêu. Chồng vùng không tăng mức chậm; mỗi vùng có thời gian riêng, chỉ tác dụng trên vùng an toàn.
### 4. Hồi phục
- Grounded đứng/crouch/đi/chạy bấm dùng hợp lệ tự dừng và hồi ngay, cả khi cầm bóng; 2,5 giây hồi 1 HP, tối đa 3. Đầy HP không bắt đầu/tiêu hao.
- Input di chuyển đang giữ lúc bắt đầu hồi phải thả rồi nhấn lại mới hủy; hoàn tất không tự chạy lại theo phím cũ. Input di chuyển mới/trúng bóng reset về 0, dừng hồi và giữ món; trúng bóng vẫn trừ HP. Bấm dùng lại mới bắt đầu lại; hoàn thành mới tiêu hao.
- Bắt đầu hồi hủy tích. Ném/jump/dash/dùng món khác hủy hồi trước rồi thực hiện hành động mới nếu hợp lệ; giữ món hồi.
- HP về 0 hoặc hiệp kết thúc thì không tiếp tục hồi. Đây là nguồn hồi HP duy nhất trong hiệp.

## VIII. Sân và shrink — vùng nguy hiểm đã chốt
- Sân vật lý24 ×16m; biên ngoài/vạch giữa chặn người ở mọi tư thế, bóng được qua vạch.
- Clock Playing từng hiệp60/90/120/150/180s, safe còn80/60/40/20/0% diện tích **ban đầu**; chiều rộng/sâu nhân sqrt(ratio), đối xứng x0/z0, warning3s.
- Giữ full floor/collider, không tường shrink/clamp/teleport/đẩy người vào. Xét X/Z trong danger, jump thường vẫn damage.
- Mỗi slot nhận ngay1HP rồi tối thiểu1 gameplay giây giữa hai lần. Ra/vào không reset/bỏ qua cooldown, về safe ngừng tick. Không ragdoll/knockback/khóa input, damage hủy heal; cooldown vùng không miễn bóng.
- M3 ragdoll/Falling/GettingUp bảo vệ đến trả điều khiển, body mới đáp safe current half. HP0 loại một lần; cuối180 override bảo vệ/jump, batch hòa và hủy respawn.
- Attack vẫn va chạm full floor; Free grounded trong danger liên tục1s mới recall đúng receiver/safe, không đổi deadline; Held/charge không zone recall.
- Xóa floor item vùng mới danger, giữ inventory/buff/lifetime; glue/safe spawn/drop/return/respawn dùng safe query. Pause/countdown/recovery đóng băng, takeover giữ cooldown/timer; round/rematch reset đầy sân.

## IX. Máu và vòng đời hiệp — gameplay đã chốt, luồng màn hình cần thiết kế
- Đầu hiệp HP 3, stamina đầy, hồi chiêu sẵn sàng, sân đầy; xóa utility/buff/glue từ hiệp trước.
- Ngẫu nhiên bên nhận bóng hiệp 1; luân phiên qua mọi hiệp tiếp theo, gồm hiệp hòa. Nhân vật/ball theo điểm ở mục XIII.
- Chuẩn bị 3 giây; sau đó mới cho điều khiển và chạy đồng hồ gameplay.
- Trúng bóng hợp lệ trừ 1 HP và ragdoll; còn HP thì trở lại sau khoảng 4–5 giây với HP còn lại. 0 HP bị loại, chỉ trở lại hiệp sau.
- Hai bên bị loại cùng bước xử lý thì hòa. Bóng trúng → shrink/sát thương vùng → hồi máu là thứ tự sự kiện cùng thời điểm; kết thúc hiệp thì không xử lý thêm.
- Cần thiết kế đoạn kết hiệp/chuyển hiệp/màn kết quả, menu, thoát và mất kết nối; xem mục XVII.

## X. Những khối cần hoàn thiện trước khi triển khai toàn bộ
1. Điều khiển, cơ chế từng động tác và thông số camera; camera cố định và đủ bốn động tác đã được chốt.
2. Quỹ đạo, va chạm, vòng đời và nhặt bóng.
3. Luật chống giữ/bỏ mặc bóng và phân phối bóng đầu hiệp.
4. Đặc tả từng utility và quy tắc kho/spawn.
5. Sân, shrink và tương tác với mọi vật thể.
6. HP, sát thương, hồi phục và các giá trị thử.
7. Luồng menu/phòng/trận, mất kết nối, thoát trận và chơi lại.
8. Thiết kế kỹ thuật online: quyền quyết định trạng thái, đồng bộ và xử lý độ trễ.
9. Phong cách đồ họa/âm thanh; danh sách model, animation, VFX, SFX và UI.
10. Lộ trình milestone, tiêu chí hoàn thành và kiểm tra.

Không cần đóng băng mọi con số trước prototype. Cần định nghĩa quy tắc và tình huống đặc biệt, còn các thông số cần thử phải được nhận diện rõ.

## XI. Lộ trình đề xuất
1. **Prototype chuyển động và camera:** nhân vật/sân tạm; thử khả năng đọc đường bóng và độ cao.
2. **Vòng chơi với một bóng:** nhặt, hai kiểu ném, va chạm, mất máu và thu hồi bóng.
3. **Hiệp và trận:** shrink, loại/hòa, tối đa năm hiệp và kết quả.
4. **Utilities ban đầu:** hai ô, nhặt/dùng, găng/glue/hồi phục theo đặc tả đã chốt; không đổi trực tiếp khi kho đầy.
5. **Phòng online 1v1:** đồng bộ gameplay, quyền quyết định kết quả, kiểm tra hai máy và độ trễ.
6. **Hoàn thiện trải nghiệm:** UI, model/animation/âm thanh, hướng dẫn và bản Windows.

Lộ trình chưa chốt. Thiết kế kỹ thuật online cần thực hiện trước phần code gameplay, kể cả khi thử cảm giác chơi ban đầu không dùng mạng. Không cam kết thời gian milestone khi đặc tả và kiến trúc chưa hoàn tất.

## XII. Bảng thông số khởi đầu — đã chốt cho prototype
Người dùng đã duyệt toàn bộ bảng để dùng cho prototype và điều chỉnh sau khi chơi thử. Đây là các giá trị đầu vào đã chốt cho prototype, chưa phải cân bằng cuối cùng. Những luật còn mở ở phần khác không tự trở thành quyết định đã chốt. Nếu một đoạn cũ còn yêu cầu thử/cân bằng cùng thông số, bảng này xác định giá trị ban đầu đã duyệt.

| Hạng mục | Giá trị prototype đã duyệt |
|---|---|
| Tích đầy lực bình thường | 1 giây |
| Giới hạn kiểm soát bóng | 30 giây; 10 giây cuối đếm ngược trên đầu người kiểm soát |
| Bóng tự do đúng sân bên nhận | Hạn nhặt15 giây gameplay, chỉnh Inspector; giữ vị trí/vật lý, bên nhận tự F trong1,2m; không có Free8 |
| Bóng Free sai sân bên nhận | Dừng ổn định≤0,1m/s trên sàn, chờ2 giây gameplay liên tục rồi safe point bên nhận; người không đẩy Free |
| Sprint | Stamina đủ chạy liên tục 3 giây; hồi từ cạn đến đầy trong 6 giây; bắt đầu hồi sau 1 giây ngừng sprint |
| Dash | Hồi chiêu 3 giây; khoảng cách còn phụ thuộc kích thước sân |
| Hồi phục | Bấm dùng tự dừng khi grounded, hồi 1 máu sau2,5 giây |
| Găng trợ lực | Tốc độ bóng tăng 30%; thời gian tích đầy giảm từ 1 giây còn 0,5 giây |
| Glue | Walk/sprint/crouch chậm50%, vùng5 giây, radius2m; grounded khóa bắt đầu jump; airborne hoàn thành cú jump, cắt dash khi vào vùng |
| Spawn utility | Đợt đầu sau 20 giây; mỗi 20 giây có một đợt mới; 1 món mỗi bên mỗi đợt |
| Utility trên sân | Tối đa3 món mỗi bên tính chung; tự spawn30 gameplay, đồ bỏ ngân sách15 gameplay chỉ giảm dưới sân |
| Shrink | 60/90/120/150/180 giây, safe80/60/40/20/0% diện tích ban đầu; toàn bộ sàn vẫn tồn tại |
| Cảnh báo shrink | Báo trước 3 giây |

Đã chốt M4b: expire trước spawn cùng thời điểm; cap3 xét độc lập mỗi bên, vị trí thử có giới hạn. Các giá trị tỷ lệ sân, tốc độ, khoảng nhặt và độ cao nằm ở mục XIII. Hai kiểu ném hiện tại không có quỹ đạo vòng cung.

## XIII. Tỷ lệ sân, camera và chuyển động — đã chốt cho prototype
Người dùng đã duyệt toàn bộ khối này cho prototype và điều chỉnh sau khi chơi thử. Các số đo là tỷ lệ thiết kế, không phải cam kết mô phỏng chính xác dodgeball thật.

| Hạng mục | Đề xuất |
|---|---|
| Sân ban đầu | Hình chữ nhật24 ×16m, mỗi bên12 ×16m |
| Điểm bắt đầu | Nhân vật cách vạch giữa 6 m, ở giữa chiều sâu sân; bóng đặt cách vạch giữa 4 m bên được nhận |
| Camera | Cố định, nhìn đủ sân và đường bóng trên cao; nghiêng khoảng 60° so với mặt sân; khung nhìn không thay đổi khi shrink |
| Di chuyển thường | 4,5 m/s |
| Sprint | 7 m/s; giữ nguyên các mốc stamina ở bảng XII |
| Crouch | 2,2 m/s |
| Dash | 2,5 m trong 0,15 giây; chỉ bắt đầu khi chạm sân |
| Jump | Đỉnh cao 1,4 m tính từ vị trí bàn chân; một chu kỳ khoảng 1 giây; không nhảy kép |
| Nhân vật tạm | Cao 1,8 m khi đứng, 0,8 m khi crouch; bề ngang khoảng 0,7 m |
| Bóng tạm | Đường kính 0,3 m; tâm bóng sệt cao 0,45 m, bổng cao 1,6 m so với sàn; đã duyệt làm mốc thử theo loại ném |
| Tốc độ bóng | 12–22 m/s theo lực cho cả sệt/bổng, găng +30% |
| Quỹ đạo hai loại | Hướng xuất phát ngang; sệt/bổng khác độ cao ban đầu, cùng rơi dưới trọng lực và bật tường giữ sát thương theo mục V. Không có chế độ ném vòng cung riêng |
| Nhặt | F trong 1,2 m; ưu tiên bóng khi tay trống, rồi utility gần nhất hợp lệ |
| Vùng glue | Bán kính 2 m; các hiệu ứng và thời gian theo các phần đã duyệt |

Độ cao 0,45 m/1,6 m là mốc **xuất phát**, không phải độ cao được khóa suốt đường bay. Quyết định mới ở mục V bổ sung rơi và luật giảm tốc sau sàn; không khôi phục chế độ ném vòng cung cũ. Hiệu ứng/bóng đổ phân biệt loại bóng; cần thử lại cửa sổ né.

Hình sân chữ nhật/trái-phải, góc camera, tốc độ/độ cao/khoảng cách trong bảng này đã được duyệt cho prototype. Biên sân, hướng shrink và các luật tương tác trong bảng rà cuối đã chốt cho prototype ở mục XIV.

## XIV. Luật tình huống đặc biệt — bảng rà cuối đã chốt cho prototype
Người dùng đã duyệt các nhóm luật trong bảng rà cuối sau khi thay phản ứng trúng bóng bằng ragdoll. Các luật kết quả, bóng/nhặt/thu hồi, tích lực, găng, glue, hồi phục, sân/shrink và spawn của bảng đó đã chốt. Các chi tiết phụ ngoài bảng được ghi rõ là đề xuất. Ragdoll/respawn theo mục XVI được ưu tiên khi có ngoại lệ.

### 1. Bắt đầu và kết thúc hiệp
- Ngẫu nhiên chọn bên nhận bóng hiệp 1 của mỗi trận; luân phiên qua mọi hiệp tiếp theo, gồm hiệp hòa.
- Mỗi hiệp có 3 giây chuẩn bị. Chỉ khi hết chuẩn bị mới cho điều khiển và chạy đồng hồ gameplay.
- Hiệp mới: HP 3, stamina đầy, hồi chiêu sẵn sàng, sân đầy đủ, không giữ utility/buff/vùng glue từ hiệp trước; đặt lại nhân vật và một bóng theo các điểm đã duyệt.
- Nếu cả hai bị loại trong cùng bước xử lý thì hiệp hòa, vẫn tính vào năm hiệp.
- Khi bóng trúng đúng lúc shrink hoặc hồi hoàn thành: xét trúng bóng và hết máu trước, rồi shrink nếu hiệp còn diễn ra, rồi hồi nếu hiệp vẫn còn diễn ra. Hiệp đã kết thúc không xử lý thêm hồi hoặc thay kết quả.

### 2. Bóng, nhặt và thu hồi
- Bóng đang bay chỉ gây sát thương đối phương trong bản 1v1; bỏ qua va chạm với người ném. Luật với đồng đội ở 2v2/3v3 thiết kế sau.
- Trúng đối phương hợp lệ gây 1 điểm máu, rồi bóng mất sát thương và rơi/lăn thành bóng tự do; một lần ném chỉ gây sát thương một lần.
- Bóng tự do có thể nhặt ngay trong tầm dù còn lăn. Bóng còn sát thương không được nhặt.
- Chỉ bên có ReceiverSlot mới được F nhặt bóng Free trong1,2m, gồm center; utility theo luật riêng. Không tranh nhặt center.
- Ưu tiên bóng khi tay trống, rồi utility gần nhất; kho đầy không tự đổi món.
- Áp dụng đầy đủ luật lượt/timeout/retrieval tại mục V.3: một cú ném mỗi lượt, 30 giây từ pickup; ném hợp lệ hoặc timeout chuyển quyền đúng một lần. Không phụ thuộc crossing.
- Bóng Free đúng sân bên nhận chờ tự F trong hạn15, kể cả đang lăn; không có Free8. Free sai bên dừng ổn định trên sàn rồi chờ2 giây liên tục mới về cùng receiver; ngoài vùng1s và timeout chuẩn bị30 không phải chờ dừng. Attack ở sân người ném vẫn bay/nảy đến khi tiêu damage hoặc fallback ngoài vùng.
- Safe point trên sàn hiện tại, cách center4m và clamp; Free không sát thương. M2 chưa shrink.

### 3. Tích lực và hành động
- Chỉ bắt đầu/duy trì tích lực khi đứng yên, đi bộ hoặc crouch.
- Chuyển sang sprint/jump/dash khi đang tích: hủy tích lực, giữ bóng; không tự ném khi thả nút cũ hoặc khi tiếp đất.
- Tích đầy không tự ném; có thể giữ đầy, nhưng đồng hồ kiểm soát vẫn chạy.
- Đề xuất hướng/điểm ngắm được cập nhật trong lúc tích và lấy theo con trỏ lúc thả nút. Độ cao tâm bóng sệt 0,45 m/bổng 1,6 m đã chốt cho prototype; không tự đổi loại theo tư thế.
- Đề xuất bóng thường không có sát thương vùng. Phương án cũ không knockback/stun đã được thay bằng yêu cầu ragdoll theo lực và cơ thể mới rơi từ trên trời ở mục XVI. Đã chốt bảo vệ khỏi sát thương từ lúc ragdoll đến khi đứng dậy và điều khiển lại; kết thúc bảo vệ ngay khi trả điều khiển. Xác cũ chỉ va chạm sàn/tường, không cản bóng hoặc người.
- **Đã chốt:** dự kiến crouch né bổng, jump né sệt, đứng bình thường có thể trúng cả hai; kiểm chứng lại cửa sổ né với chuyển động rơi theo mục V. Tường giữ sát thương; chỉ sau tiếp xúc sàn và độ lớn vận tốc ≤ ngưỡng mới mất sát thương. Găng tăng tốc 30% cho cả hai, không tăng sát thương.
- Chỉ một kiểu tích lực hoạt động tại một thời điểm; nút kiểu còn lại không tạo thêm bóng/cú ném.

### 4. Găng
- Bấm kích hoạt tiêu hao món và giải phóng ô; nhân vật có một hiệu ứng chờ cho lần ném hợp lệ tiếp theo.
- Hiệu ứng còn đến khi ném hợp lệ hoặc hiệp kết thúc; hủy tích, thu hồi bóng, đổi quyền bóng và thay cơ thể không tiêu hao buff (M4b đã chốt).
- Không kích hoạt găng thứ hai khi đã có một hiệu ứng chờ; giữ lại món thứ hai, không cộng dồn.
- Kích hoạt găng trước khi bắt đầu tích lực; không dùng găng khi đang tích.
- M4b: chỉ HUD local hiện buff găng đang chờ; thông số bóng đã ném được đồng bộ, không công khai kiểu ném trước release.

### 5. Glue
- **Đã chốt:** bấm sử dụng glue mở vùng chọn hình tròn có chuột làm tâm; bấm chuột để tạo vùng tại sân đối phương. Khi xác nhận hợp lệ, tạo vùng 5 giây. Bỏ phương án tự ném projectile bay 0,6 giây trước đây.
- **Đã chốt:** chỉ tâm phải trên phần vùng an toàn sân đối phương; vòng tròn được lấn qua vạch giữa hoặc mép sân.
- Đã chốt chuột trái xác nhận, chuột phải/Esc hủy; được di chuyển lúc chọn, chỉ đặt hợp lệ mới tiêu hao. M4b dùng màu cảnh báo tâm không hợp lệ và trạng thái chọn chặn ném bóng; xem mục XV.
- Đã chốt glue không gây sát thương, giảm 50% tốc đi bộ/sprint/crouch.
- Grounded trong vùng keo không bắt đầu jump. Người đã airborne vẫn hoàn thành cú jump; đáp xuống vùng mới khóa jump và áp giảm tốc. Ra khỏi vùng hoặc vùng hết hạn trả điều khiển; vùng chồng nhau không cộng dồn. Jump không miễn sát thương bóng.
- Đang dash mà vào vùng keo: dừng dash; không hoàn lại hồi chiêu.
- Nhiều vùng keo chồng nhau không làm chậm hơn 50%; mỗi vùng giữ thời gian tồn tại riêng.
- Hiệu ứng chỉ tồn tại trên phần vùng an toàn sau shrink.

### 6. Hồi phục và hành động khác
- Cho hồi khi grounded đứng/crouch/đi/chạy: authority chấp nhận và dừng movement, không yêu cầu dừng trước; không bắt đầu airborne/dash/protected hoặc ngoài Playing. Phím di chuyển cũ bị chặn đến khi thả; nhấn mới hủy, hoàn tất không tự chạy theo phím cũ. Không reset stamina/cooldown hoặc đồng hồ chuẩn bị30.
- HP đã đầy 3: không bắt đầu hồi và không tiêu hao món.
- Bắt đầu hồi hủy tích lực đang chuẩn bị. Muốn ném, dùng utility khác, jump hoặc dash thì hủy hồi trước và thực hiện hành động mới nếu hợp lệ; món hồi giữ lại.
- Các luật reset/dừng khi di chuyển hoặc trúng bóng, bấm dùng lại và tiêu hao khi thành công theo phần đã chốt.

### 7. Sân và shrink
- Dùng luật danger mục VIII/XXVIII: full floor24 ×16, safe query riêng; năm mốc60/90/120/150/180, safe area80/60/40/20/0% ban đầu, warning3s.
- Đi/crouch/jump/dash trong danger nhận ngay1HP, tối thiểu1 gameplay giây theo slot; ra/vào không reset, pause/recovery/takeover giữ deadline, không ragdoll từ vùng.
- M3 protected ragdoll/respawn không zone damage và đáp safe current half; jump thường vẫn nhận. Cuối180 batch hòa và hủy respawn.
- Item floor danger xóa, inventory giữ; glue/spawn/drop/return safe-only. Full floor tương tác Attack, Free grounded danger1s mới recall.

### 8. Đợt utility
- Ba loại có xác suất bằng nhau, mỗi bên random độc lập loại/vị trí; cùng lịch đã duyệt.
- Sinh trong vùng an toàn của đúng bên, không chồng vật thể hay ngay dưới nhân vật; toàn bộ sàn vật lý vẫn tồn tại.
- Đồ hết hạn được xóa trước khi xét đợt sinh mới. Bên đã có đủ 3 món dưới sân (spawn và đồ bỏ tính chung) thì bỏ qua món mới của bên đó; bên kia vẫn được sinh nếu còn chỗ.
- Không sinh thêm khi hiệp đã kết thúc hoặc trong thời gian chuẩn bị.

Quy tắc trên không quyết định phím điều khiển, UI/menu, networking, mất kết nối hoặc art. Các khối đó cần thiết kế tiếp sau khi chốt gameplay.

## XV. Điều khiển bàn phím/chuột — đã chốt, preview prototype M4b
| Thao tác | Phím/nút đã chốt |
|---|---|
| Di chuyển | WASD |
| Nhắm | Di chuyển chuột |
| Sprint | Giữ Shift |
| Crouch | Giữ Ctrl |
| Jump | Space |
| Dash | Alt; theo hướng WASD, không có hướng di chuyển thì theo hướng nhắm |
| Nhặt bóng/utility | F |
| Utility ô 1/2 | Q / E |
| Ném sệt | Giữ chuột trái tích lực, thả để ném |
| Ném bổng | Giữ chuột phải tích lực, thả để ném |
| Hủy tích lực | R; giữ bóng |
| Menu | Esc khi không trong trạng thái chọn vị trí glue |

Glue dùng trạng thái chọn vị trí riêng; các quy tắc M4b đã chốt:
1. Q/E tại ô glue mở vòng tròn bám theo chuột.
2. Đã chốt chuột trái xác nhận đặt; chuột phải/Esc hủy. Đã chốt không kích hoạt tích/ném bóng bằng chuột trong trạng thái chọn; release sau cancel/confirm cũng bị fence.
3. Chưa xác nhận thì giữ món và ô vẫn bị chiếm. Đặt hợp lệ mới tiêu hao và giải phóng ô.
4. Người chơi vẫn có thể di chuyển khi chọn; các đồng hồ tiếp tục chạy. Bị loại hoặc hết hiệp hủy chọn.
5. Tâm phải trên vùng an toàn sân đối phương; không đặt hợp lệ thì không tiêu hao. Vòng chọn báo màu xanh/đỏ cho vị trí hợp lệ/không hợp lệ.
6. Phần vòng tròn lấn sang sân mình ảnh hưởng cả người dùng/đồng đội theo luật glue đã chốt. Phần ngoài safe không chịu glue, dù physical floor/người vẫn tồn tại.

Người dùng đã chọn bộ điều khiển, sửa hủy tích lực sang R và duyệt bảng rà cuối: cho di chuyển khi chọn glue, trái đặt/phải hoặc Esc hủy, chỉ đặt hợp lệ mới tiêu hao. Chặn ném trong trạng thái chọn và màu báo không hợp lệ là đề xuất phản hồi/input phụ.

## XVI. Ragdoll khi trúng bóng và cơ thể thay thế
### 1. Đã chốt từ yêu cầu người dùng
- Phản ứng trúng bóng mang cảm giác vật lý thực tế, hài hước và dễ thương.
- Nhân vật trúng bóng chuyển sang ragdoll. Bóng nhẹ khiến văng nhẹ; bóng càng mạnh khiến văng xa hơn, thể hiện lực cú ném.
- Khi bị đánh trúng trong lúc jump, có phản ứng hất lên cao để tạo cảm giác hài hước; hướng và mức lực cụ thể cần thử.
- Một cơ thể mới rơi từ trên trời xuống vị trí trung tâm nửa sân của người bị trúng. Cơ thể mới vẫn có vật lý trong lúc rơi.
- Sau khi cơ thể mới chạm sàn thì đứng dậy; người chơi điều khiển trở lại để tiếp tục hiệp.
- Xác cũ biến mất ngay khi cơ thể mới xuất hiện và bắt đầu rơi; không chờ đứng dậy.
- HP về 0: bị loại, không có cơ thể thay thế trong hiệp đó; chỉ trở lại ở hiệp sau.
- Còn HP và ragdoll bị hất vào danger/khỏi sân: vẫn respawn tại safe current half. M3 protected không áp dụng cho jump thường; shrink không mất floor.
- Tổng thời gian từ trúng bóng đến điều khiển lại khoảng 4–5 giây, gồm chờ xem ragdoll, cơ thể mới rơi và đứng dậy. Không chờ xác cũ dừng hẳn làm điều kiện bắt buộc.
- Yêu cầu này thay thế đề xuất cũ không có knockback/stun. Sát thương bóng cố định 1 điểm không thay đổi; lực hất không làm tăng sát thương.
- Được bảo vệ khỏi sát thương từ lúc bị trúng và chuyển ragdoll đến khi cơ thể mới đứng dậy và trả điều khiển. Không có thời gian bảo vệ bổ sung sau khi điều khiển lại.
- Xác ragdoll cũ chỉ va chạm sàn/tường để giữ chuyển động vật lý, không cản bóng hoặc người chơi.
- Đã chốt bộ chi tiết bổ sung cho prototype: giữ utility/buff/stamina, không reset do thay cơ thể; hồi chiêu tiếp tục chạy. Đối phương vẫn chơi và các đồng hồ/shrink vẫn chạy trong khoảng 4–5 giây.
- Bóng đi xuyên cơ thể đang được bảo vệ, không mất sát thương vì chạm cơ thể này.
- Điểm thả là trung tâm phần nửa sân còn tồn tại. Hiệp kết thúc thì hủy respawn.
- Cơ thể mới không mất HP vì tiếp đất/nảy. Nếu lệch khỏi sân trước khi đứng dậy, đưa về điểm an toàn để hoàn tất respawn.

### 2. Chi tiết trình bày và kỹ thuật (prototype M3 ở mục XXV)
- Đề xuất kỹ thuật tách HP của người chơi khỏi cơ thể vật lý. Hành vi đã chốt: giữ HP còn lại và không reset utility/buff/stamina/hồi chiêu/đồng hồ khi thay cơ thể.
- Chuỗi dự kiến: trúng bóng → trừ 1 HP → ragdoll/văng → nếu còn HP thì tạo cơ thể rơi xuống sau khoảng chờ → tiếp đất → animation đứng dậy → trả điều khiển. Nếu hết HP thì giữ phản ứng ragdoll nhưng không tiếp tục respawn trong hiệp.
- Lực hất tăng theo tốc độ bóng tại va chạm, gồm tăng tốc từ găng. Dùng mức lực và độ xoay có giới hạn để dễ nhìn, thử riêng khi đứng/crouch/jump.
- Mốc tổng 4–5 giây đã duyệt; phân chia thời gian chờ/rơi/đứng dậy và độ cao rơi, độ nảy vẫn cần thử.
- Đã chốt điểm thả ở trung tâm phần nửa sân còn tồn tại và hủy respawn khi hiệp kết thúc. Cần thử cách thả/tiếp đất an toàn với vật lý.
- Đã chốt đồng hồ hiệp, shrink và các hành động hợp lệ của đối phương tiếp tục trong lúc người bị trúng đang ragdoll/trở lại.
- Đã chốt bảo vệ khỏi sát thương đến khi điều khiển lại; bóng đi xuyên cơ thể đang được bảo vệ, không mất sát thương vì chạm cơ thể này.
- Đã chốt xác cũ không cản bóng/người và xóa ngay lúc tạo cơ thể mới bắt đầu rơi. Đề xuất xác không nhặt bóng/đồ hoặc kích hoạt utility.
- Khi HP về 0, xác ragdoll có thể tồn tại trong đoạn kết hiệp rồi được dọn khi chuyển hiệp; chưa chốt thời gian kết hiệp.

### 3. Chi tiết bổ sung đã chốt cho prototype
1. Xóa xác cũ ngay lúc tạo cơ thể mới bắt đầu rơi. Xác không nhặt đồ/dùng utility là đề xuất kỹ thuật phụ.
2. Giữ utility/buff/stamina; hồi chiêu/đồng hồ tiếp tục chạy, không reset do thay cơ thể. Stamina tiếp tục theo luật hồi thường là cách áp dụng đề xuất.
3. Điểm thả ở vùng an toàn thuộc nửa sân của người đó; toàn bộ sàn vật lý vẫn tồn tại. Nếu hiệp kết thúc (kể cả shrink cuối), hủy quá trình trở lại.
4. Đối phương tiếp tục chơi trong 4–5 giây. Bóng đi xuyên xác cũ và cơ thể mới đang được bảo vệ.
5. Cơ thể mới rơi/nảy không mất HP. Nếu lệch khỏi sàn trước khi trả điều khiển, đưa về điểm an toàn trung tâm phần sân còn tồn tại rồi đứng dậy; không coi đây là một lần bị loại hoặc một chuỗi ragdoll mới. Cách giữ được mốc 4–5 giây cần thử với vật lý/animation.

Các nhóm luật của bảng rà cuối ở mục XIV đã được duyệt riêng sau khi chốt ragdoll. Chi tiết vật lý/animation và các dòng ghi đề xuất phụ vẫn cần thử hoặc quyết định kỹ thuật.

## XVII. Menu, phòng online và kết nối
### 1. Đã chốt
- Bản đầu phòng riêng online 1v1; tạo phòng và nhập mã, ghép trận người lạ để sau.
- Chỉ nhập tên hiển thị, không bắt người chơi đăng ký/đăng nhập tài khoản trong UI bản đầu. Cơ chế xác thực/định danh kết nối kỹ thuật chọn sau; tên hiển thị không tự được coi là định danh để khôi phục phiên.
- Một người mất kết nối trong trận: tạm dừng tối đa 15 giây để kết nối lại; quá hạn người mất kết nối thua trận.
- Tạm dừng nghĩa là không tiếp tục gameplay: giữ HP, vị trí, bóng, inventory/buff và tiến trình đang diễn ra; dừng đồng hồ hiệp/giữ bóng, shrink, cooldown, stamina, spawn/expire và chuyển động vật lý/ragdoll. 15 giây chờ kết nối tính bằng thời gian thực, không dùng đồng hồ gameplay đã dừng.
- Yêu cầu mất kết nối áp dụng cho người chơi bất kỳ, gồm chủ phòng. Thiết kế kỹ thuật phải xác định cách giữ/khôi phục trạng thái khi chủ phòng không còn kết nối; chưa chọn công nghệ hoặc coi khả năng này là đã triển khai.

### 2. Luồng trải nghiệm — các quy tắc bảng rà đã chốt cho prototype
- Đã chốt chỉ dùng tên hiển thị. Đề xuất bố cục menu chính có Chơi online, Cài đặt, Thoát; Chơi online có Tạo phòng hoặc Vào phòng bằng mã.
- Đề xuất bố cục phòng chờ hiển thị tên hai người, mã phòng để chia sẻ, Sẵn sàng/Hủy sẵn sàng và Rời phòng.
- Đủ hai người và cả hai sẵn sàng thì tự bắt đầu đếm ngược chuẩn bị 3 giây đã duyệt, không cần nút bắt đầu riêng.
- Esc trong trận mở Cài đặt/Rời trận, không tạm dừng trận online. Rời trận cần xác nhận để tránh bấm nhầm; chủ động rời khi đang đấu tính thua.
- Cuối hiệp cho xem kết quả/điểm và ragdoll khoảng 3 giây, rồi reset và chuẩn bị hiệp mới 3 giây. Chỉ chuyển hiệp nếu trận chưa kết thúc.
- Cuối trận hiển thị thắng/thua/hòa và điểm. Chơi lại trở về phòng chờ cùng đối thủ, cả hai sẵn sàng lại; Rời phòng về menu.
- Đề xuất mã sai/phòng đầy/phòng đang đấu thì báo lý do và giữ màn nhập để thử lại.

### 3. Chi tiết kết nối — các quy tắc bảng rà đã chốt cho prototype
- Hiện thông báo người đang mất kết nối và đếm ngược 15 giây. Tự thử kết nối lại về đúng phiên/ô người chơi cũ; không yêu cầu nhập lại mã trong cửa sổ chờ.
- Kết nối lại trong hạn: đồng bộ trạng thái đã giữ, đếm ngược 3 giây rồi tiếp tục đúng trạng thái; không bắt đầu lại hiệp hoặc hồi đầy HP.
- Quá hạn: kết thúc cả trận do mất kết nối, không chỉ xử thua một hiệp.
- Nếu cả hai đều mất kết nối và không phục hồi trong hạn: hủy trận, không ghi một bên thắng. Cách xác định/hiển thị kết quả phải phù hợp với kiến trúc online.
- Mất kết nối ở phòng chờ chưa bắt đầu trận không tính thua. Nếu khách rời thì chủ phòng tiếp tục chờ; nếu chủ phòng rời thì đóng phòng, khách về menu với thông báo.
- Đề xuất mất kết nối sau khi kết quả trận đã được quyết định không thay đổi kết quả.

### 4. Cần thiết kế tiếp
- HUD và phản hồi ragdoll/buff/glue/shrink theo bản đề xuất ở mục XVIII.
- Kiến trúc online, quyền quyết định trạng thái/kết quả, định danh phiên, đồng bộ vật lý và cơ chế phục hồi.
- Phong cách art, model/animation/VFX/SFX, milestone và tiêu chí kiểm tra.

## XVIII. HUD và thông tin trong trận — mức thông tin đã chốt, bố cục đề xuất
| Vị trí | Nội dung đề xuất |
|---|---|
| Trên giữa màn hình | Điểm trận, hiệp hiện tại/tối đa 5; thông báo chuẩn bị/kết quả hiệp |
| Trên trái/phải | Đã chốt công khai HP của cả hai; đề xuất tên và 3 biểu tượng HP mỗi người |
| Dưới màn hình | Stamina của mình, dash sẵn sàng hoặc thời gian hồi; utility hai ô Q/E, loại đồ và trạng thái dùng được |
| Trên đầu nhân vật đang cầm bóng | Đếm ngược kiểm soát 10 giây cuối đã chốt; không hiển thị cả 30 giây trên đầu |
| Khi mình tích lực | Thanh lực của mình, biểu tượng Sệt/Bổng; hướng ngắm cập nhật theo chuột |
| Khi hồi phục | Thanh tiến trình 2,5 giây của mình; phản hồi khi bị ngắt, món vẫn còn |
| Khi ragdoll/trở lại | Thông báo mình đang trở lại, thời gian còn lại; báo rõ kết thúc bảo vệ khi trả điều khiển |
| Khi chọn glue | Vòng bán kính 2 m theo chuột, báo tâm hợp lệ/không hợp lệ; hướng dẫn trái đặt, phải/Esc hủy |
| Khi sắp shrink | Đếm ngược 3 giây và phần sàn sắp thành vùng nguy hiểm được đánh dấu; âm thanh cảnh báo là phần trình bày đề xuất |
| Khi mất kết nối | Lớp thông báo tạm dừng, tên người mất kết nối, đếm ngược 15 giây; không nhận input gameplay |

### Nguyên tắc đề xuất
- Không đặt panel lớn che phần sân chơi. Ưu tiên mép màn hình và thông báo ngắn.
- Stamina, cooldown và hai món đang giữ chỉ là thông tin của người chơi mình; không thêm panel kho đối phương.
- Găng đã kích hoạt có dấu hiệu trên HUD của mình; phản hồi dễ nhận biết trên nhân vật/bóng là đề xuất art.
- Bóng sệt/bổng khi đã bay phải phân biệt bằng cả hình/hiệu ứng và màu, có bóng đổ để đọc độ cao qua camera trên cao.
- Đã chốt kiểu ném sệt/bổng chỉ công khai cho đối phương khi bóng được ném; giấu kiểu trong lúc tích lực. Thanh lực/nhãn kiểu của mình chỉ mình thấy.
- Để đáp ứng việc giấu kiểu, dùng chung động tác/hiệu ứng tích lực và vị trí cầm bóng cho hai loại ở cùng trạng thái di chuyển. Không thêm icon, màu, đường ngắm hoặc tư thế tay tiết lộ kiểu trước khi thả. Tư thế crouch/jump vẫn quan sát được bình thường, không phải dấu hiệu xác định kiểu ném.
- Khi thả bóng, phản hồi hình/màu/hiệu ứng phải giúp nhận ra sệt/bổng ngay; cách thể hiện cụ thể cần chọn khi làm art.
- Đã chốt hiển thị HP của cả hai người.
- Trong trạng thái không điều khiển được, HUD nói rõ Đang trở lại hoặc Đang chờ kết nối; không dùng chung một thông báo gây nhầm.

## XIX. Prototype bằng khối và hướng art về sau
### 1. Đã chốt
- Prototype ban đầu dùng các khối cơ bản; model và animation hoàn chỉnh làm sau. Không đổi thứ tự này vì câu hỏi về hướng art.
- Hình dáng nhân vật về sau lấy nhân vật trong Fall Guys làm tham khảo; chi tiết thiết kế riêng của Dodge & Dislodge chưa được tạo.
- Bối cảnh sân thể thao trong nhà. Sân 24 × 16 m và camera giữ khung; shrink đổi vùng an toàn thành vùng nguy hiểm, giữ toàn bộ sàn/collider. Cơ thể replacement đáp vào vùng an toàn theo luật đã chốt.
- Ragdoll cần cảm giác vật lý, hài hước và dễ thương.

### 2. Cách thể hiện prototype đề xuất
| Thành phần | Prototype |
|---|---|
| Nhân vật điều khiển | Capsule/khối đơn giản, màu khác nhau cho hai bên |
| Ragdoll | Khi đến milestone ragdoll, ghép thân/tay/chân bằng khối đơn giản có liên kết vật lý để thử lực và chuyển động |
| Đứng dậy | Chuyển từ cơ thể vật lý sang trạng thái điều khiển bằng cách đơn giản; animation đứng dậy hoàn chỉnh để sau |
| Bóng | Sphere, phân biệt hai loại khi đã ném bằng màu/hiệu ứng tạm |
| Sàn | Sàn vật lý luôn đầy 24 × 16 m; overlay danger/warning theo shrink, vạch giữa và biên rõ |
| Nhà thi đấu | Chỉ bố trí tường/khung đơn giản khi cần đọc biên; chưa dựng môi trường chi tiết |
| Utilities | Khối/icon khác nhau cho găng, glue và hồi phục |
| HUD/VFX/SFX | Dùng hình/hiệu ứng/âm tạm đủ phân biệt trạng thái để thử gameplay |

### 3. Hướng art về sau — đề xuất
- Hình khối tròn, dễ thương, tay/chân dễ đọc, màu rõ ở camera trên cao; mức độ giống phong cách tham khảo sẽ chọn khi bắt đầu thiết kế model.
- Dùng một model nền/rig chung cho hai bên, khác màu trang phục/dấu hiệu đội; chưa làm hệ thống tùy biến ở bản đầu.
- Nhà thi đấu cách điệu, sàn đầy cố định; màu vùng nguy hiểm/cảnh báo và đường biên phải dễ đọc, không dùng art sàn biến mất.
- Hoàn thiện model/rig/animation/VFX/SFX sau khi thử ổn chuyển động, bóng và chuỗi ragdoll/respawn.
- Danh sách tài nguyên và cách tạo/được cấp phép sẽ chốt trong kế hoạch sản xuất; chưa yêu cầu tạo model ngay.

## XX. Ngân sách và kiến trúc online — ràng buộc đã chốt, phương án kỹ thuật đề xuất
### 1. Ngân sách đã chốt
- Ưu tiên 0 đồng cho dịch vụ online trong prototype; chấp nhận hạn mức thử nghiệm.
- Không tự bật trả phí, thuê máy chủ hoặc nâng gói vì vượt hạn mức. Theo dõi usage trước các buổi thử online.
- Không suy ra miễn phí vô hạn hoặc cam kết chi phí 0 đồng cho bản phát hành.

### 2. Công nghệ đề xuất sau khi kiểm tra tài liệu ngày 09/10/2026
| Thành phần | Vai trò |
|---|---|
| Netcode for GameObjects (NGO) | Đồng bộ đối tượng/trạng thái game theo GameObject/C# |
| Multiplayer Services SDK (MPS/Sessions) | Tạo/vào phòng bằng mã, vòng đời phiên và kết nối |
| Distributed Authority (DA) | Kết nối phiên và hỗ trợ chuyển session owner khi người này mất kết nối |
| Unity Authentication, anonymous sign-in | ID kỹ thuật tự động; người chơi vẫn chỉ nhập tên hiển thị |
- MPS là SDK dùng phối hợp các dịch vụ có thể được tính phí; không phải mọi dịch vụ đi kèm đều miễn phí vô hạn. Dùng SDK MPS thay vì thêm SDK Lobby/Relay riêng đã deprecated theo tài liệu hiện tại.
- Theo bảng giá Unity đã kiểm tra: DA miễn phí tối đa 6.000 giờ kết nối/tháng và 100 GiB egress/tháng; Lobby miễn phí 10 GiB/tháng mỗi nhóm khu vực US+EU hoặc Asia+Australia; Authentication ghi Free.
- Đây là ứng viên chính để kiểm chứng, chưa phải bộ package đã cài/test trên project người dùng. Phiên bản package được chọn theo Editor/manifest thực tế khi bắt đầu.
- Unity ghi rõ DA có hạn chế cho game cạnh tranh cần dự đoán chuyển động chính xác và tương tác vật lý giữa nhiều chủ sở hữu. Phải thử bóng nhanh và va chạm trước khi chốt lâu dài.
- Việc session tự đổi owner không tự hoàn thành toàn bộ luật tạm dừng/phục hồi 15 giây của game. Phải tự xây logic giữ slot, snapshot, tạm dừng, khôi phục và timeout.
- Reconnect API yêu cầu người chơi còn là thành viên phiên. Nếu đã bị loại khỏi phiên, phải thử luồng join lại bằng ID cũ và khôi phục slot từ trạng thái game; không tạo người chơi/HP mới.

### 3. Quyền quyết định và dữ liệu đề xuất
- Một MatchState do session owner hiện tại quản lý: điểm/hiệp, HP, hai slot người chơi, phase, thời gian, bóng, utility/buff, spawn/shrink và trạng thái ragdoll/respawn.
- Trạng thái người chơi trong trận tồn tại riêng với cơ thể GameObject. Đổi xác hoặc tạo lại đối tượng sau reconnect không xóa HP/inventory/cooldown.
- Bóng và quyết định trúng/HP/thu hồi tập trung tại một authority để tránh hai máy tự kết luận khác nhau. Thử độ trễ với vị trí nhân vật được đồng bộ trước khi quyết định cần prediction/lag compensation.
- Input chạy tại máy người chơi; cách mô phỏng/hiệu chỉnh chuyển động khi online được chọn qua spike bóng nhanh, không hứa NetworkTransform mặc định đủ cho mọi độ trễ.
- Ragdoll tay/chân chủ yếu là trình bày vật lý: đồng bộ sự kiện trúng, hướng/lực, mốc bắt đầu và pha trở lại; tránh bắt mỗi khớp vật lý quyết định HP/kết quả. Chất lượng đồng bộ hình ảnh và root trajectory cần thử.
- Kiểu ném sệt/bổng và aim preview của mình không được gửi thành trạng thái công khai trước khi thả, để tuân thủ luật giấu kiểu lúc tích.
- Snapshot tối thiểu gồm phase/hiệp/điểm, stable player IDs, HP, vị trí/vận tốc/hướng, trạng thái di chuyển, stamina/cooldown, ball state/owner/transform/velocity/control time, inventory/buff, đồ trên sân và hạn, glue, shrink, hồi máu, ragdoll/respawn phase/time.
- Khi mất kết nối: máy còn lại giữ snapshot và dừng gameplay; takeover nếu cần; đếm 15 giây bằng thời gian thực. Khôi phục đúng ID/slot, đồng bộ snapshot, đếm 3 giây rồi tiếp tục. Không hồi đầy HP hoặc làm mới hiệp.
- Mạng DA phù hợp để thử private-room prototype với mức tin cậy client; không coi kiến trúc này là chống gian lận cho bản ranked/public.

### 4. Spike mạng bắt buộc trước tích hợp đầy đủ
1. Dùng hai capsule/khối, phòng riêng hai người và tên hiển thị; chạy được hai tiến trình độc lập.
2. Đồng bộ một bóng nhanh và kiểm tra chỉ một authority xử lý sát thương.
3. Cắt mạng khách rồi phục hồi trong hạn: pause, trạng thái giữ nguyên, trở lại đúng slot.
4. Cắt mạng người tạo phòng/session owner rồi phục hồi: người còn lại giữ trạng thái, không mất phòng/trận, phục hồi được cùng slot.
5. Timeout 15 giây xử thua; cả hai mất kết nối không phục hồi thì hủy; nối lại không nhân đôi cơ thể/bóng hoặc hồi HP.
6. Kiểm tra đang ragdoll/hồi máu/tích lực và gần shrink khi ngắt mạng; không chạy timer hoặc gây thêm sát thương trong lúc pause.
- Chỉ coi spike đạt sau khi có kiểm tra thực tế. Nếu thất bại, nghiên cứu cách khắc phục/giải pháp mạng khác; không tự bỏ yêu cầu khôi phục chủ phòng hoặc đổi ngân sách.

### 5. Nguồn chính thức đã kiểm tra
- [UGS pricing](https://unity.com/products/gaming-services/pricing)
- [MPS billing and subservices](https://docs.unity.com/en-us/mps-sdk/mps-billing)
- [Migrate session host](https://docs.unity.com/en-us/mps-sdk/session-host-migration)
- [DA concepts and limitations](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/terms-concepts/distributed-authority.html)
- [Join/reconnect session](https://docs.unity.com/en-us/mps-sdk/join-session)
- [Anonymous sign-in](https://docs.unity.com/en-us/authentication/use-anon-sign-in)
- [Network physics](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/physics.html)

## XXI. Module và thứ tự milestone — đề xuất kế hoạch triển khai
### 1. Phân chia module
| Module | Trách nhiệm |
|---|---|
| Core/Rules | HP, điểm/hiệp, event order, timer và luật trạng thái; không phụ thuộc UI |
| Player | Input, chuyển động/crouch/jump/dash, stamina, collider |
| Ball | Tích/ném/nhặt, đường bay, hit và recall |
| Utilities | Kho hai ô, spawn, găng/glue/hồi phục |
| Arena | Sân, biên, shrink, điểm spawn/return an toàn |
| Match | Chuẩn bị, chơi, pause/reconnect, kết hiệp/trận |
| Networking | Định danh, phiên, ownership, đồng bộ/snapshot; cầu nối với module gameplay |
| Presentation | Camera, HUD/menu, animation, ragdoll, VFX/SFX |
| Config | Các mốc prototype, tách khỏi logic để thay sau chơi thử |

### 2. Milestone và tiêu chí
| Mốc | Kết quả có thể thử | Điều kiện hoàn thành |
|---|---|---|
| M0 — Spike mạng | Hai khối vào phòng và thử kết nối lại | Các ca khách/chủ phòng mất mạng, snapshot và timeout ở mục XX đạt; ghi các hạn chế độ trễ |
| M1 — Chuyển động/camera | Sân và nhân vật bằng khối | Đủ bốn động tác, stamina/cooldown, không qua vạch; camera đọc được crouch/jump |
| M2 — Một bóng | Nhặt, hai kiểu ném, tích/hủy, HP và recall | Đúng độ cao/counter, 1 HP/hit, bóng mất sát thương đúng lúc; các timer không bị reset sai |
| M3 — Ragdoll/respawn | Cơ thể ghép khối văng theo lực, cơ thể mới rơi xuống | Còn HP trở lại 4–5 giây, giữ trạng thái; 0 HP bị loại; bảo vệ và ngoại lệ rơi khỏi sân đúng |
| M4a — Vòng hiệp/trận | Ready, kết hiệp/trận, chơi lại | Reset, hòa/tối đa5 hiệp/3 thắng, recovery và rematch cùng phòng; xem mục XXVI |
| M4b — Utilities | Hai ô, spawn, găng/glue/heal | Hook event/reset M4a, recovery và input; xem XXVII/test/progress |
| M4c — Shrink | Vùng an toàn thu hẹp, giữ full floor | Physical/safe query riêng, cooldown damage, safe respawn/return và reset; bằng chứng tại docs/m4c-testing.md |
| M5 — Online đầy đủ | Hai máy chơi cả trận với các khối | Kết quả/HP/ball/utility/shrink thống nhất; reconnect giữ cả trạng thái đang diễn ra |
| M6 — HUD/menu/bản thử Windows | Có thể vào phòng, chơi, chơi lại và thoát | Luồng đã chốt hoạt động; thông báo đọc rõ, không lộ kiểu ném lúc tích |
| M7 — Art và polish | Model theo hướng tham khảo và nhà thi đấu | Rig/animation/VFX/SFX thay đồ tạm mà không thay luật; kiểm tra lại cửa sổ né và hitbox |
- M0 kiểm chứng rủi ro mạng sớm, vẫn chỉ dùng các khối. Các mốc gameplay sau đó có thể thử offline nhưng phải giữ ranh giới dữ liệu/ownership đã thiết kế.
- Không dựng model hoàn chỉnh trước M1–M4. Không thêm matchmaking, 2v2/3v3, clone/flash hoặc tùy biến nhân vật vào phạm vi prototype.
- Thời lượng từng mốc ước lượng sau M0/M1, dựa trên 5–10 giờ/tuần và tiến độ thực tế. Chưa cam kết ngày hoàn thành khi chưa có project hoặc phép thử mạng.
- Trước code cần chọn project template/phiên bản package thực tế, chốt các bố cục HUD/menu còn là đề xuất và chuyển luật thành backlog nhỏ có tiêu chí kiểm tra. Người dùng chưa cung cấp repo/project để kiểm tra hoặc sửa code.

## XXII. Bắt đầu triển khai — checklist M0
### 1. Chuẩn bị project thực tế trên Windows
- Nếu chưa tạo project: Unity Hub → New project, dùng Unity 6.6 đã cài, chọn Universal 3D (URP), tên thư mục/project DodgeAndDislodge, đặt trên SSD.
- Nếu đã có project 3D của dự án: kiểm tra template, phiên bản và những gì đã có trước khi sửa; không tạo bản trùng hoặc ghi đè.
- Mở project trong Unity một lần để hoàn tất import; kiểm tra Console và lưu scene thử.
- Mở đúng thư mục gốc project trong VS Code; thư mục phải chứa Assets, Packages và ProjectSettings.
- Lưu bản thiết kế vào docs/game-design.md trong project để Codex tại máy người dùng có nguồn yêu cầu. File cần lấy từ bản thiết kế đã lưu, không tự suy ra mọi quyết định từ một prompt ngắn.
- Ghi phiên bản Editor đầy đủ từ ProjectSettings/ProjectVersion.txt và package từ Packages/manifest.json/packages-lock.json; không chỉ dựa trên nhãn Unity 6.6.
- Theo dõi project bằng Git với ignore phù hợp Unity, giữ Assets/.meta, Packages và ProjectSettings; tránh đưa Library/Temp/build vào lịch sử. Repo/remote chưa được tạo trong phiên này.
- Liên kết project với Unity Cloud và xác định project ID/environment trước thử UGS. Đây là thao tác cần làm trên project thực tế, chưa thực hiện từ cuộc trò chuyện.
- Package ứng viên: com.unity.netcode.gameobjects, com.unity.services.multiplayer; Authentication và các dependency theo package thực tế. Dùng bản released tương thích, ghi lại version; không pin theo ví dụ tài liệu cũ.
- Không bật gói trả phí. Chọn phương án nằm trong hạn mức đã chốt và theo dõi usage.

### 2. Chia M0 thành các bước nhỏ
| Bước | Phạm vi | Tiêu chí |
|---|---|---|
| M0a | Khởi tạo dịch vụ/ID ẩn danh, tạo/vào/rời phòng riêng 2 người; hai capsule và chuyển động cơ bản | Hai tiến trình với hai profile/ID khác nhau vào cùng phòng; mỗi người chỉ điều khiển capsule của mình |
| M0b | MatchState nhỏ: HP/phase/timer thử, snapshot và đổi session owner | Máy còn lại giữ được dữ liệu khi khách hoặc người tạo phòng mất kết nối |
| M0c | Pause/rejoin/timeout | Giữ slot và trạng thái, dừng gameplay, cửa sổ 15 giây, 3 giây trước resume; timeout/kết thúc đúng, không nhân đôi |
| M0d | Bóng nhanh/va chạm và pha vật lý tối thiểu | Kiểm tra authority và cảm giác dưới độ trễ; quyết định tiếp tục DA hay điều chỉnh kỹ thuật |
- M0a là đầu việc đầu tiên; không triển khai toàn bộ trận/utility/ragdoll/art cùng lúc.
- Kiểm tra trên một máy có thể dùng Editor + bản Windows, với profile Authentication khác nhau. Khác tên hiển thị chưa đủ bảo đảm khác ID. Sau đó thử hai máy/hai mạng để kiểm tra internet thực tế.
- Không gọi M0 hoàn thành chỉ vì hai capsule xuất hiện; phải đạt các ca mất kết nối chủ phòng và khách.
- Console sạch là kiểm tra đầu tiên; các ca mạng phải chạy thực tế và ghi kết quả, không dùng log giả.

### 3. Prompt khởi đầu cho Codex tại project thực tế
> Đọc docs/game-design.md, ProjectSettings/ProjectVersion.txt, Packages/manifest.json và Packages/packages-lock.json nếu có. Kiểm tra hướng dẫn repo hiện có và code hiện tại trước khi sửa.
>
> Thực hiện M0a của Dodge & Dislodge: scene thử bằng các khối, anonymous authentication, tạo phòng riêng tối đa 2 người, vào phòng bằng mã, rời phòng và đồng bộ capsule/chuyển động cơ bản qua NGO + MPS + Distributed Authority.
>
> Kiểm tra API từ các package đang cài và tài liệu chính thức tương ứng, không sao chép API cũ một cách mặc định. Nếu thiếu package, chỉ rõ package released tương thích cần cài. Không tự bật dịch vụ trả phí hoặc thay đổi luật thiết kế.
>
> Tách ID/profile test khỏi tên hiển thị để Editor và bản Windows trên cùng máy dùng hai ID khác nhau. Chỉ người sở hữu capsule được nhận input cho capsule đó.
>
> Giữ thay đổi trong phạm vi M0a. Tạo hướng dẫn thiết lập Unity Cloud, mở scene, chạy hai tiến trình và các bước kiểm tra. Ghi rõ những gì đã kiểm tra và những gì cần người dùng chạy trong Editor/Windows; không tuyên bố đã thử online nếu chưa chạy.
>
> Chưa triển khai utility, toàn bộ match, reconnect 15 giây hoặc art hoàn chỉnh trong M0a; chuẩn bị cấu trúc để làm M0b/M0c tiếp.

### 4. Tài liệu chuẩn bị
- [Universal 3D / tạo project URP](https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/creating-a-urp-project/creating-a-new-project-with-urp)
- [MPS get started](https://docs.unity.com/en-us/mps-sdk/get-started)
- [Authentication profile management](https://docs.unity.com/en-us/authentication/profile-management)
- Đọc tài liệu theo package version đã cài khi bắt đầu code. Quickstart trong repo multiplayer docs cũ đã archived; không coi số version/API của ví dụ đó là hiện hành.


## XXIII. Tiến độ prototype hiện tại — M1 (10/10/2026)

Project: `F:/Dodge&Dislodge/dodge-and-dislodge/Dodge&Dislodge`; Unity 6000.6.5f1 / NGO 2.13.3 / MPS 2.3.3, Cloud đã liên kết. Không đổi package/Cloud/billing.

M0a/M0b checkpoint đã được người dùng xác nhận. M0c giao diện TEST reconnect, countdown interruption, cancel/phòng mới, Leave/forfeit và timeout hai chiều đã được người dùng thử; không đồng nghĩa mất mạng thật/kill/hai mạng đã đạt. M0d luật mới đã được người dùng thử Editor + Windows: tường phản xạ → hit; sau sàn ≤8 mất damage, >8 còn damage; pause/takeover/reconnect giữ bóng và spent damage. Đây là kết quả thủ công của người dùng.

M1 triển khai scene M1MovementPrototype riêng, owner motion snapshot (feet/velocity/aim/geometry/action progress/stamina/delay/cooldown), collider ngang .7m, đứng1.8/crouch.8. Walk4.5/sprint7/crouch2.2; stamina3s, delay1s và refill6s; jump apex1.4/1s; dash2.5m/.15s cooldown3s; camera60°, toàn sân20×12 và jump/ball, mỗi slot giới hạn nửa sân. Dash > jump > crouch > sprint > walk; dash chốt hướng, jump steer walk; cạn stamina phải nhả Shift để sprint lại. Menu chỉ chặn input cục bộ; pause/recovery/countdown đóng băng tiến trình/timer. Phục hồi toàn motion và collider trước ACK; giữ hạn15s/countdown3s.

Ném TEST chỉ idle/walk/crouch; hit authority quét capsule geometry crouch/jump/target moving, không invulnerability. Luật bóng mới và một HP/hit giữ nguyên. Chưa có nhặt/tích/ném/thu hồi M2, utilities/shrink/ragdoll/art/vòng đấu đầy đủ.

M1 đã qua core, asset validation và NGO/UTP loopback. Đã thử **Cloud thật Editor batch + Windows headless cùng máy**, hai Auth profile riêng, với động tác scripted: geometry đứng/crouch, chặn RPC ném sprint/jump/dash/giả slot, guest rejoin giữa jump và creator rejoin giữa dash sau takeover; giữ deadline, tiến trình/stamina/delay/cooldown/collider/HP/bóng Free, countdown3s và resume, đúng2 capsule/1MatchState; hit sau takeover. RTT47–58ms, một reader shot echo133,6ms; không injected latency. Đây không phải kiểm tra WASD/mouse/UI hoặc mất mạng thật/kill/hai máy. Giới hạn và checklist cụ thể ở docs/m1-testing.md; chưa kết luận DA đủ cho gameplay cạnh tranh.


## XXIV. M2 — prototype một bóng, hạn nhặt15/chuẩn bị30 và Free không đẩy được (11/10/2026)

Scene `Assets/Scenes/M2BallLoopPrototype.unity`, Windows `Builds/M2Windows/DodgeDislodge.exe`. M2 dùng một MatchState NetworkVariable atomic (NGO2.13.3/MPS2.3.3, DA), không thêm NetworkObject bóng.

Snapshot có `PickupWindowStarted`, `PickupTimerRunning`, `PickupDeadline`, `PickupRemainingSeconds`, `PickupSeconds`, `ReceiverSlot` riêng, holder Authentication ID/slot, `Turn` (bắt đầu1 mỗi hiệp, tăng một lần khi ném hợp lệ hoặc timeout), số transfer/possession, active preparation/deadline và shot ID/generation. Deadline tính trên MatchElapsed đã đóng băng khi pause; remaining được tính từ deadline trên cùng clock. Khi nhặt không tăng Turn, chỉ bắt đầu hạn30. Một ném được chấp nhận tăng Turn/Transfers và đổi ReceiverSlot ngay. Request bị từ chối chỉ bị tiêu thụ sequence để không replay, không đổi quyền/timer.

Free nằm đúng nửa sân người nhận được giữ vị trí và lăn thật, nhặt được khi còn lăn. Hạn nhặt15 bắt đầu khi sẵn sàng, gồm đầu hiệp, tạm dừng khi sai sân/ngoài vùng/chờ chuyển và tiếp tục remaining khi trở lại; không có Free8s. Hết15 chuyển quyền/đặt bóng một lần, bên mới có15 mới; F thành công kết thúc15 rồi mở30. Free sai bên lăn/nảy đến khi dừng ổn định trên sàn (mặc định≤0,1m/s), ngủ tại chỗ rồi chờ2 giây gameplay liên tục mới về safe point cùng receiver. Vị trí/deadline chờ được serialize; chuyển động vật lý/sàn/tường/rời vùng ổn định reset chờ; capsule Free không đẩy được nên không hủy chờ. Ngoài vùng liên tục1s và preparation timeout30 không phải chờ dừng. Attack không đổi vị trí vì đi qua center hoặc quay về sân người ném; giữ gravity/sweep/22m/s, wall damage, floor speed cutoff và một hit/HP của M0d. Một step tiếp tục xử lý phần đường còn lại sau bounce/contact và bỏ contact của quỹ đạo cũ nếu retrieval đổi generation/vị trí.

F trong1.2m, giữ/thả L/R, charge1s tuyến tính12–22, R hủy. Crouch/đi bộ/idle được ném; sprint/jump/dash hủy. Charge/kiểu trước release chỉ local. Giữ sửa input sau UI: fresh press được nhận ngay, UI-origin hold không tự tích, focus/menu/R/stance/room/generation hủy không ném muộn. HUD hiện receiver, hạn nhặt15 đang chạy/tạm dừng, ai chuẩn bị30, đang lăn/đã dừng và thời gian chờ chuyển còn lại; không suy quyền từ quả bóng nằm đâu. `M2BallRules.RetrievalDestination` là điểm nối vị trí cuối; presentation sau này có thể theo dõi `Recalls`, `LastRecallAt`, reason và generation để chạy hoạt ảnh. Hiện vẫn spawn tại safe point khi hết hạn, chưa thêm hoạt ảnh.

M2 vẫn chỉ có Preparing3s→Playing và hook TEST hiệp M0b; chưa M4 vòng thắng/round-end/reset toàn bộ, ragdoll, utility, nhặt tự động, prediction hoặc lag compensation. Cloud scripted ở các lượt trước dùng luật lượt cũ, không xác nhận luật mới. Người dùng đã báo GUI Windows nhặt/tích/thả của bản trước đạt; GUI Editor từng có lỗi và đã sửa bằng code/regression, chưa tự xác nhận giữ/thả thật trong lượt luật mới. Phân loại kiểm tra và hướng dẫn ở [m2-testing.md](m2-testing.md).

DA tiếp quản checkpoint đã publish; không bảo đảm các frame cục bộ chưa flush khi crash. Quyền mới không reset receiver/deadline/shot; guard Room/Auth/epoch/writer/frozen revision vẫn giữ. Mất mạng thật, kill tiến trình và hai máy/hai mạng chưa kiểm chứng.

## XXV. M3 — ragdoll và cơ thể thay thế (11/10/2026)

M2 đã được **người dùng kiểm tra GUI và xác nhận** các luật: một cú ném/lượt, chuẩn bị30, nhặt15, dừng ở sân người ném rồi chờ2, Free không bị đẩy, bóng hit bật/văng và đúng1HP. Đây là kết quả thủ công của bản M2 trước M3; không tự suy ra M3 online đạt.

M3 dùng scene riêng `Assets/Scenes/M3RagdollPrototype.unity`, tái sử dụng sân/camera, M1Player identity, phòng/recovery và M2. Hit hợp lệ commit một revision gồm HP−1, damage bóng đã tiêu thụ và body event. Authority xét phase trước quét capsule; Ragdoll/Falling/GettingUp/Eliminated không nhận damage hoặc làm tiêu damage của bóng. Hết bảo vệ đúng lúc Playing trở lại, không thêm miễn sát thương. HP0 vẫn văng ragdoll nhưng Eliminated, không thay thế trong hiệp. Chỉ NextRound chủ động mới hồi HP theo luật đầu hiệp; chưa có M4.

Body presentation thay thế tách khỏi NetworkObject player. Ragdoll và body mới gồm6 khối Rigidbody/ConfigurableJoint (thân/đầu/hai tay/hai chân), trong PhysicsScene riêng chỉ có sàn/tường. Authority tự step PhysX theo gameplay clock; reader kinematic đọc pose. Không Rigidbody hoặc NetworkTransform tranh quyền trên controller M1; xác/khối rơi không tham gia physics world có người/bóng. Giữ phản xạ chính quả bóng0,45 và mọi luật M2.

MatchState thêm snapshot `Bodies`: Auth/slot/round/body generation/hit shot/event; phase/protection suy từ phase; phase deadline/simulation cursor; hit position/velocity/kick; safe feet; retained motion/resources; pose/linear/angular velocity của cả6 khối và cấu hình. Publish mặc định20Hz, physics≤1/120s. Đây là snapshot prototype dùng chung revision với HP, chưa có prediction/lag compensation; joint solver sau khôi phục không hứa khớp từng bit giữa máy.

Mặc định Inspector `Assets/M3/BodySettings.asset`: xem ragdoll2,5s, thả từ4,5m, đứng dậy1,05s; mục tiêu~4,5s gameplay tổng. Fall guard1,8s, get-up guard1,5s; body lệch/kẹt được đưa về safe center và hoàn tất đứng dậy, log reason/count, không thêm hit/HP/event/generation. Không chờ corpse dừng. Corpse mất ngay khi generation Falling xuất hiện. Điểm center có seam `CenterOfBounds` cho phần sân còn tồn tại; hiện dùng sân đầy, chưa shrink.

Lực thể hiện bằng vận tốc hất ban đầu: ngang=min(8m/s,0,3×tốc độ bóng tại hit); lên=2+0,06×tốc độ, thêm2,5m/s khi airborne. Kick và vận tốc tổng gồm motion trước hit giới hạn12m/s; xoay ban đầu3rad/s, cap8rad/s; damping tuyến tính0,25 và xoay0,8. Rigidbody/joint giới hạn vận tốc, depenetration2m/s, projection5cm/10°, self-collision tắt. Lực không tăng damage. Các thời gian, độ cao, lực/cap chỉnh Inspector và được chụp vào snapshot, không đổi luật khi takeover.

Hit hủy action/input/charge chỉ người bị trúng. Stamina/delay/dash cooldown lưu và tiến triển theo luật idle thường; không refill/reset do body mới. Đối phương, clock và timer bóng15/30/2/1 tiếp tục; pause/recovery/countdown mới dừng tất cả body/time. Control return đặt controller M1 đứng tại safe center, giữ Auth/slot/owner, generation fence chặn pose/request cũ và yêu cầu thả phím/chuột đang giữ trước input mới.

Recovery giữ mọi bone pose/velocity/generation/deadline/progress, không bắt đầu lại chuỗi. Ragdoll/body mới/collider M1 được dựng đúng snapshot trước ACK; kinematic trong pause/countdown rồi nạp vận tốc khi authority resume. Deadline chạy trên gameplay clock đã đóng băng; reconnect15s realtime/countdown3 giữ nguyên. Không async callback riêng cho tạo body; RoundEnd/MatchEnd dừng generation, Leave/phòng mới dọn physics scene. Commit mất quyền bị rollback về snapshot hiện tại. Chưa triển khai art/animation đầy đủ, utilities, shrink hay M4; get-up bằng khối và seam chuyển bóng M2 giữ nguyên.

Các nguồn API đã đối chiếu: NGO2.13.3 installed NetworkVariables/INetworkSerializable và Unity [PhysicsScene.Simulate](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/physicsscene/simulate), [Rigidbody.linearVelocity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody-linearVelocity.html), [giới hạn angular velocity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody-maxAngularVelocity.html), [ConfigurableJoint](https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/joints-section/create-configurable-joint/configurable-joints-driving-forces). PhysicsScene.CreateScene/Simulate dùng trong Play mode; fixture native cũng chạy Play.

Kết quả thực sự chạy và các ca cần GUI/Cloud được ghi tại [m3-testing.md](m3-testing.md); kết quả M2 của người dùng không thay cho bằng chứng M3.

Request F/throw mang cả body generation và input generation; input generation đổi khi hit/trả điều khiển/kết thúc. Request gửi trong bảo vệ không được chấp nhận muộn sau khi Playing, ngay cả khi room/epoch/ball token còn hợp lệ. Tiếp đất lấy callback va chạm PhysX với sàn riêng; không suy ra từ độ cao. Camera M3 dùng FramingHeight9 để thấy cơ thể đang rơi.

Kiểm chứng M3 ngày 11/10/2026: compile/assets/build PASS; native PhysX 8 ca trả điều khiển sau 4,558s; NGO/UTP fixture qua takeover từng pha. Cloud thật scripted Editor + Windows cùng máy qua một cú sệt 22m/s Windows → Editor, đúng 1 HP/event, cùng pha/generation và 2 identity; trả điều khiển sau 4,554s, tác vụ cleanup phòng hoàn tất. GUI M3, Cloud recovery từng pha, mất mạng thật/kill/hai mạng/RTT chưa kiểm chứng; xem phân loại đầy đủ và log tại [m3-testing.md](m3-testing.md).

## XXVI. M4a — vòng hiệp/trận và chơi lại (11/10/2026)

M4a triển khai ready → Preparing3 → Playing → RoundEnd3 → hiệp mới/MatchEnd, dùng snapshot MatchState hiện có, NGO2.13.3/MPS2.3.3/DA. Scene riêng `Assets/Scenes/M4aMatchLoopPrototype.unity`; các scene M0–M3 giữ cho regression. Utilities/shrink/heal chưa làm; Playing không tự hết sau mốc140s tham khảo của prototype trước. Không phân thắng bằng HP hoặc thêm hiệp phụ.

- Ready/Hủy ready xác thực Auth với NGO sender/slot, room/match/lobby/round/recovery epoch và sequence. Một ready không khởi động; đủ hai peer nhận snapshot và hai ready mới tự chuẩn bị3s. Input và timer nhặt/chuẩn bị bóng chỉ chạy khi Playing.
- Cuối bước authority: hit trước, điểm nối shrink rồi heal cho bước sau, cuối cùng thu cả hai slot HP0 mới quyết định. Một sống thắng, cả hai0 hòa. Hiệp hòa vẫn tăng số hiệp thực tế. Điểm chỉ cộng một lần với ResolvedRound. Đạt3 thắng hoặc đã chơi5 thì chốt kết quả; sau5 so wins, bằng nhau hòa.
- Kết hiệp khóa gameplay/damage mới, hủy charge/respawn/timer bóng. Private ragdoll cuối vẫn mô phỏng3s khi không pause; không tạo body thay thế trong đoạn này. Sau đó reset hiệp hoặc mở kết quả trận. Cả preparing và round-end có đồng hồ pha độc lập với MatchElapsed chỉ tiến trong Playing; pause đóng băng, resume tiếp phần còn lại.
- Reset giữ Auth/slot/wins; HP3, stamina đầy/cooldown0, thế đứng, feet x=-6/+6,z=0. Tăng body/input/ball generation; dọn rig cũ bằng luồng M3 và giữ đúng một sphere không collider. Một bóng Free ở safe point: chọn FirstSide ngẫu nhiên một lần mỗi trận, sau đó (FirstSide+Round-1)%2, gồm hòa. Pickup15 chỉ mở trong Playing.
- Snapshot bổ sung MatchGeneration, LobbyGeneration, ready, rematch mask, CompletedRounds/ResolvedRound/RoundWinner, phân bóng đầu, kết quả đã chốt (match/score/reason/winner) và request sequences. Kết quả cũ được giữ khi về Waiting và khi trận mới bắt đầu; chỉ kết quả được chốt tiếp theo thay vùng kết quả cuối. Một Play again chỉ chuyển lựa chọn của chính người bấm sang chờ đối thủ, không xóa kết quả của đối thủ. Khi cả hai đồng ý (hoặc đối thủ đã rời phòng), về Waiting, cả hai phải ready lại. Chỉ StartMatch mới tăng MatchGeneration/reset điểm/số hiệp.
- Forfeit và reconnect timeout chốt cả trận với lý do, không cộng một hiệp hoặc chuyển hiệp mới. Sau kết quả đã chốt, mất kết nối/Leave không thay kết quả. Recovery15s thực/countdown3s riêng với countdown pha; phòng chờ không tính thua. DA chỉ giữ checkpoint đã publish; không còn authority thì không suy đoán winner.
- Giữ M1, M2 pickup15/preparation30/một shot/lượt, dừng+chờ2s, ngoài vùng1s, Free không bị người đẩy; wall giữ damage, floor cutoff8 và hit1HP. Giữ M3 renderer sáu bone, protected/respawn/gen và scene filter private physics đã sửa. Hook RoundReset có match/round scope cho module sau; chưa thêm utilities/buff/glue/shrink hay hoạt ảnh chuyển bóng.

Kiểm tra thực tế và ca người dùng cần chạy: `docs/m4a-testing.md`. Các TEST tạo thắng/hòa là fixture authority-only đi qua bộ kết quả chung, không thay bằng chứng hit thật/GUI.

Cập nhật M4a: các đoạn M2/M3 phía trên ghi phạm vi scene từng mốc; scene M4a đã bổ sung vòng hiệp/trận ở mục XXVI. Kết quả M3 GUI/reconnect do người dùng xác nhận được ghi riêng trong m4a-testing.md. M4a đã compile/build, qua regression offline và7 ca Cloud scripted Editor+Windows cùng máy, có10 ảnh native renderer. Fixture điểm, thao tác scripted và GUI thủ công được phân biệt trong tài liệu; một exception cleanup SDK được ghi rõ. Mất mạng thật/kill/hai máy/hai mạng/RTT chưa kiểm chứng.

## XXVII. M4b — kho và utilities (11/10/2026)
M4b scene `Assets/Scenes/M4bUtilitiesPrototype.unity` tiếp nối M4a; giữ scene cũ. M4a GUI do người dùng xác nhận Ready/hit/reset/3–0/hòa5/rematch/ngắt lại countdown/Leave; ghi phân loại tại `docs/m4b-testing.md`.
Kho Q/E cố định, duplicate cùng loại, F authority ưu tiên ball Free hợp lệ rồi utility gần nhất trên nửa sân mình1,2m. Hai món đầy không tự đổi; không shift E sang Q. Utility visual không collider/Rigidbody.
Spawn20s đầu và mỗi20 Playing,1/bên, loại/vị trí random độc lập1/3; cap3/bên gồm cả đồ bỏ, tự spawn lifetime30; expire trước spawn, tối đa24 vị trí thử, reject/bỏ qua có counter. Query floor thực + rect snapshot chuẩn bị seam shrink, chưa shrink.
Găng consume item khi kích hoạt, pending buff giữ qua cancel/ball retrieval/chuyển quyền/đổi M3 body; không stack, từ chối khi đang charge. Accepted throw mới consume buff atomic: full0,5s, speed×1,3 (15,6–28,6), damage1. Thông số shot đã áp buff được snapshot để takeover không áp lại/quay về22.
Glue preview local radius2; L confirm valid opponent floor, R/Esc cancel giữ món, cancel/confirm fenced khỏi ball charge/release. Q/E cùng ô hủy preview; ô khác hủy cũ rồi chọn/dùng mới. Move được trong preview. Public region5 gameplay, cả hai grounded walk/sprint/crouch×0,5; grounded khóa jump, airborne vẫn hoàn thành cú jump và landing áp khóa; exit/expiry trả điều khiển, no stack; dash bị chặn lúc start trong region hoặc cắt segment tại entry khi đang dash, không refund cooldown.
Heal2,5 gameplay tự dừng từ grounded đứng/crouch/đi/chạy, HP1/2; complete+1 tối đa3 mới tiêu ô. Movement/hit/action hủy giữ món và đưa progress/deadline về0, không auto restart. Recovery/countdown đóng băng tiến trình. Giữ ball30; không heal Protected/HP0/kết hiệp. M4c tích hợp: hit → shrink → batch result resolver → utility maintenance/heal nếu hiệp còn Playing và hai bên còn sống, không hồi sống lại ở cùng step lethal hit.
Utility state nằm persistent MatchState theo Auth/slot, đầy đủ IDs/lifetimes/waves/inventory/buff/regions/heal/current request sequence, không nằm trên body. Scope room/match/round/epoch/body/input/item và sender/lease; F dùng cùng ball ledger chống lặp, nhưng utility fallback không phụ thuộc ShotId/ResetGeneration còn khớp: token bóng cũ chỉ ngăn nhặt bóng cũ; utility vẫn phải đúng room/match/round/epoch/body/input/Auth và đủ tầm. Keyboard F không phụ thuộc hover/fence của chuột ném; menu/focus/recovery/protected/glue preview vẫn chặn rõ lý do. Pause/recovery/countdown freeze timers; cached view giữ lúc reconnect, ACK trước resume cần utility visuals đã dựng. Terminal vô hiệu hóa pending effects; new round/match xóa đồ/buff/glue và reset lịch20 Playing.
HUD chỉ inventory/buff/heal của local, preview local; item dưới sân và vùng đã đặt public. Trusted DA replica vẫn giữ inventory trong snapshot để takeover, chưa bảo mật trước client sửa/debug. Không lộ kiểu ném trước release.
Thông số Inspector `Assets/M4b/UtilitySettings.asset`; checkpoint ưu tiên kho/spawn/găng được build trước và giữ riêng `Builds/M4bPriorityCheckpoint`. Progress/source/log để tiếp tục tại `docs/m4b-progress.md`; kết quả offline/Cloud/fixture/native GUI/manual được phân biệt trong `docs/m4b-testing.md`. Chưa shrink/clone/flash/art/hoạt ảnh chuyển bóng mới; không nâng package/Cloud/billing/Git.

Checkpoint M4b trước thay đổi khóa jump/hồi2,5s đã compile/validate/regression và bàn giao `Builds/M4bWindows/DodgeDislodge.exe` (367 file đối chiếu SHA, startup PASS). Năm ca Auth/MPS/DA Cloud thật Editor+Windows cùng máy đã PASS với thao tác scripted/TEST fixture: kho/spawn/găng/hit/đổi body/reset; glue/heal; Editor-authority recovery-heal; Windows-guest recovery-buff; Windows-authority recovery cùng đồ/glue còn lifetime. Có22 ảnh camera native, đã xem glyph/region hai peer và countdown. Không coi đó là GUI input thủ công hoặc mất mạng thật/kill/hai máy/hai mạng. Các attempt không đạt được giữ và giải thích riêng; progress/checklist/log index tại `docs/m4b-testing.md`, `docs/m4b-progress.md`, `Logs/M4b-evidence-index.json`.


Cập nhật M4b khóa jump/hồi2,5s: asset thật `Assets/M4b/UtilitySettings.asset` được cập nhật cùng HUD. M4b gửi fresh jump request tới authority kiểm tra Auth/lease/room/match/round/epoch/body/input và vùng glue; local chỉ áp reply hợp lệ một lần, recheck grounded/glue/phase/focus/menu trước nhảy. Reply hết hạn1s hoặc đổi authority/body/hiệp/recovery bị vô hiệu hóa; đây là hạn input, không đổi reconnect15s. Không lưu khóa jump vĩnh viễn.
Găng đã đúng công thức lerp(min,max,charge)×1,3 cho cả sệt/bổng:15,6–28,6; giữ implementation, không thêm buff/clamp22. Shot snapshot giữ LaunchSpeed/velocity/GloveApplied/AppliedChargeSeconds/ShotSpeedMultiplier; damage1/cutoff8 giữ nguyên. Hit/death/round-end chặn hoàn tất hồi cùng bước.
Lượt cập nhật đã compile/validate/build, regression offline toàn bộ PASS và ba ca Cloud thật **scripted** hai profile cùng máy PASS: glue/heal/jump request, găng min/max sệt-bổng, reconnect authority giữa hồi2,5s giữ snapshot/ACK/countdown3. Chưa xác nhận GUI Space/chuột/Q-E thủ công hoặc mất mạng thật/kill/hai máy. Bằng chứng mới trong `docs/m4b-testing.md` và `Logs/M4b-tuning-evidence-index.json`; không dùng kết quả checkpoint trước để xác nhận luật mới.


M4b bổ sung G+Q/E bỏ đúng một món theo fresh Q/E; không đồng thời dùng và không dồn ô. Authority đặt khoảng1m theo aim, thử điểm gần đó có giới hạn, trên sàn hợp lệ sân mình; floor full3/no valid point từ chối giữ món và báo HUD. Đồ dưới sân không collider/Rigidbody, nhặt F như cũ. Drop thành công mới xóa đúng ô và hủy heal/preview đang dùng item đó. Găng buff đã kích hoạt không phải inventory để bỏ.
Item ID giữ `DropBudgetStarted`/`DropRemaining`; lần bỏ đầu giới hạn phần còn lại xuống tối đa15 gameplay, nhặt lưu phần còn lại, bỏ lại không cấp15 mới. Ngân sách chỉ giảm dưới sân (ExpiresAt theo clock gameplay); ở kho giữ nguyên và không tự expire. Tự spawn vẫn30 trước khi nhặt; pickup lưu phần còn lại, lần bỏ đầu giới hạn xuống tối đa15 (nếu vốn còn dưới15 thì giữ phần nhỏ đó), không cấp thời gian mới. Snapshot có6 drop slots/ID/type/position/expiry/budget, thay inventory/drop nguyên tử; pause/takeover/recovery giữ deadline/wave/ID. Chuyển hiệp/rematch dọn toàn bộ.
Heal start chụp stop ID/motion trong persistent snapshot; authority collision/action/recovery cache dùng pose dừng ngay, owner xác nhận stop token trước tiếp tục motion. Chỉ dừng velocity/sprint, giữ pose/crouch/resources, không reset stamina/cooldown/ball30. Local fence từng phím W/A/S/D/Shift đang giữ, không mở lại khi heal complete/cancel; phím được thả rồi nhấn mới hủy. Hit/HP0/round terminal vẫn trước completion.

## XXVIII. M4c — vùng nguy hiểm (12/10/2026)

Scene `Assets/Scenes/M4cArenaShrinkPrototype.unity`, build `Builds/M4cWindows/DodgeDislodge.exe`. Luật này thay thế M4c mất sàn. Các scene M0–M4b giữ phạm vi checkpoint cũ; M4c kế thừa hai Ready, match loop M4a và utilities M4b mới nhất.

- Physical floor24 ×16m luôn tồn tại, kể cả stage cuối và floor PhysX riêng của M3. Camera cùng góc60°/khung đủ sân, biên ngoài/vạch giữa M1 giữ. Safe rectangle thu đối xứng theo Playing **từng hiệp**60/90/120/150/180, còn80/60/40/20/0% diện tích ban đầu384m²; mỗi chiều nhân sqrt(ratio), không nối tiếp. Không tường shrink/teleport/clamp vào safe zone.
- `M4cFloor.Physical/Support` là full floor; `Contains/Danger` là safe query/XZ projection. Danger đỏ, warning vàng phần sắp nguy hiểm3s, safe màu sàn. Publish20Hz, clock exact khi warning edge và pause.
- Authority gây1HP ngay khi lần đầu vào danger, rồi tối thiểu1 gameplay giây giữa hai lần trên từng slot. Snapshot cooldown/count độc lập, ra/vào không reset, jump/crouch/dash vẫn damage. Không ragdoll/knockback/khóa input, không miễn sát thương bóng trong cooldown vùng; damage hủy heal. Không dồn tick khi resume.
- M3 ragdoll/Falling/GettingUp bảo vệ tới trả điều khiển. Body mới đáp safe current half; shrink đổi safe target giữ generation/deadline/resources. ZoneHP0 hủy hành động và loại một lần, không tạo ragdoll/respawn. Cuối180 override jump/protected/respawn, batch loại tất cả còn sống và hòa qua M4a.
- Bóng hit → stage/zone damage → batch resolve → utility maintenance/heal nếu còn Playing. Terminal không tiếp tục damage/heal/recall/spawn hoặc hiệp cũ. Round/rematch reset safe full24 ×16, clock/stage/cooldown/Free timer và kho/buff theo M4a; tối đa5hiệp/3wins.
- Attack vẫn va chạm full floor/tường ở danger, giữ damage theo hit/floor≤8m/s, không zone recall. Free grounded trong danger liên tục1s mới safe return đúng receiver. Về safe trước hạn reset timer điều kiện; Held/charge không zone recall. `Loop.DangerActive/DangerSince/DangerSeconds` dùng cursor vật lý và luồng NextDeadline/Tick/Recall M2; priority prep/outside rồi danger, đặt một lần, không cấp lại pickup budget/đổi receiver. F vẫn nhặt Free ở sân mình kể cả danger nếu đúng receiver/đủ tầm; pickup nguyên tử hủy timer danger khi chuyển Held.
- Item floor danger xóa khi shrink, giữ inventory/buff/lifetime/wave. Spawn/drop/ball return/respawn chọn safe đúng bên; glue clip safe-only và preview cùng bounds. Cap3/spawn20, F trace, heal tự dừng2,5, G+Q/E/drop lifetime, găng15,6–28,6/full0,5 và mỗi lượt một cú ném giữ nguyên.
- Inspector `Assets/M4c/ShrinkSettings.asset`: mốc/ratio, DamageInterval1, FreeDangerSeconds1, warning3, publish0,05. Asset M4c MovementSettings/BallSettings riêng bounds12/8; không đổi asset checkpoint M1. Player áp movement setting scene khi spawn/reconnect. Snapshot giữ full/safe dims, stage/next/clock, cooldown/count từng slot và ball danger timer; floor/overlay/body dựng trước ACK.
- Năm TEST near đặt riêng **round clock** tại milestone−4s, không đổi match/timer bóng/item/heal hay lịch production. Không coi TEST/scripted là GUI, mất mạng thật hoặc chờ tự nhiên đủ180s.

Giữ sửa cursor publish M3 theo match/round/authority; không reset body/resources do clock trình bày RoundEnd. Bằng chứng/checklist: `docs/m4c-testing.md`. Báo cáo mất sàn cũ giữ tại `Logs/M4c-testing-before-danger.md`, không chứng minh luật danger mới.


## M6a frontend checkpoint

Scene Assets/Scenes/M6aFrontend.unity layers a separate Main Menu/Play/Lobby frontend over unchanged M4c gameplay. Logo appears only on Main; horizontal PLAY/CHARACTER/QUIT follow a connected curve, with10% hover/focus scale, rounded borderless selection and left triangle. Settings/info use bottom-right icons; CHARACTER is an explicit placeholder. Separate temporary court/character/icon assets replace missing final art; art-reference mockups are layout references, not whole-screen UI images.

Play uses display name, private Create and code Join only, with validation/busy/error/Cancel guarded cleanup. Lobby uses two Auth-bound slots, names/YOU/ready/waiting, room code/Copy/Ready/Leave. Existing M4a two-ready ->3s preparation remains the only start path; no Quick Match or Start button. Frontend releases text focus/picking and hides on gameplay; existing gameplay/menu/recovery laws remain. Theme/layout and verification limits: docs/m6a-testing.md.
