# Dodge & Dislodge — Bản thiết kế gameplay nháp
Ngày cập nhật: 09/10/2026 · Phiên bản: 0.27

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
| Bóng chạm sân/tường | Mất khả năng gây sát thương, trở thành bóng tự do có thể nhặt |
| Cách ném | Sệt bay thấp sát sàn, bổng bay ngang thân ở độ cao cố định; cả hai bay thẳng và mất sát thương khi chạm sàn/tường |
| Tích lực | Giữ để tích lực rồi thả; cả hai kiểu ném; chỉ tăng tốc độ bóng |
| Luật né theo loại bóng | Crouch né bổng, jump né sệt; đứng bình thường có thể trúng cả hai loại |
| Nhặt bóng | Đến gần và bấm nút nhặt |
| Giữ bóng quá lâu | Giới hạn 30 giây từ lúc nhặt; thả/nhặt lại, tích lực, hồi máu, dùng utility không reset hoặc dừng đồng hồ; hết giờ chuyển bóng sang đối phương |
| Cảnh báo giữ bóng | 10 giây cuối hiện đồng hồ đếm ngược trên đầu người kiểm soát |
| Nguồn utilities | Nhặt những món xuất hiện trên sân |
| Utilities bản đầu | Găng trợ lực, glue bomb và hồi phục; clone/flash để giai đoạn sau |
| Găng trợ lực | Bấm dùng để cường hóa lần ném tiếp theo: tăng tốc độ bóng và tích lực nhanh hơn |
| Glue | Vùng tròn; bấm dùng mở vùng chọn có chuột làm tâm, bấm chuột đặt; chỉ tâm phải trên phần sân đối phương còn tồn tại, vùng được lấn vạch/mép; giảm tốc đi bộ/sprint, cấm dash, cho jump, ảnh hưởng mọi người |
| Kho utility | Tối đa hai món; cho phép hai món cùng loại, mỗi món dùng riêng một lần; khi đầy không nhặt thêm đến khi dùng một món |
| Xuất hiện utilities | Hai bên cùng lịch; đợt đầu 15 giây, mỗi 15 giây sinh 1 món/bên; loại/vị trí độc lập, ba loại xác suất bằng nhau; tối đa 2 món dưới sân/bên |
| Nhận biết utilities | Thấy rõ loại món nằm trên sân trước khi nhặt |
| Utility hồi phục | Bấm dùng để đứng yên và hồi 1 điểm, tối đa 3; di chuyển hoặc trúng bóng reset về 0 và dừng hồi, giữ món; phải bấm dùng lại để bắt đầu lại |
| Hồi máu trong hiệp | Chỉ bằng nhặt và dùng utility hồi phục |
| Thu hẹp sân | Tối đa ba lần; hai lần đầu sàn biến mất, người tự rơi bị loại. Ngoại lệ ragdoll bị hất khỏi sân còn HP vẫn trở lại; lần cuối loại mọi người còn sống |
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

Đã chốt cho prototype: hai bên bị loại cùng bước xử lý thì hòa hiệp; sự kiện cùng lúc xét bóng trúng → shrink → hồi máu và dừng khi hiệp kết thúc. Người thoát phòng hoặc mất kết nối cần thiết kế ở mục XVII.

## V. Bóng — luật đã chốt cho prototype
### 1. Ném và tích lực
- Hai kiểu bay thẳng: tâm bóng sệt cao 0,45 m, bổng cao 1,6 m; đường kính 0,3 m. Crouch né bổng, jump đúng thời điểm né sệt; kiểm chứng hitbox thực tế khi chơi thử.
- Giữ chuột trái/phải để tích, thả để ném sệt/bổng. R hủy tích, giữ bóng. Tích đầy không tự ném, hướng ngắm cập nhật theo chuột và lấy lúc thả.
- Chỉ tích/ném khi đứng yên, đi bộ hoặc crouch. Sprint/jump/dash hủy tích và giữ bóng; thả nút cũ sau đó không tự ném. Chỉ một kiểu tích hoạt động tại một thời điểm.
- Tích đầy 1 giây, tốc độ 12–22 m/s; găng tích đầy 0,5 giây và tăng tốc 30%. Sát thương luôn 1 HP, không có sát thương vùng. Đường nội suy và cảm giác lực cần thử.
### 2. Va chạm và nhặt
- Bóng đang tấn công chỉ gây sát thương đối phương trong bản 1v1, bỏ qua người ném. Trúng hợp lệ một lần thì mất sát thương, rơi/lăn thành bóng tự do.
- Chạm sàn/tường thì mất sát thương. Không nhặt bóng còn sát thương; bóng tự do còn lăn vẫn nhặt được.
- F nhặt trong tầm 1,2 m, chỉ vật thuộc nửa sân mình. Bóng đúng vạch giữa: yêu cầu hợp lệ đến trước được nhận, không có hai người cùng sở hữu.
- Ưu tiên bóng khi tay trống, rồi utility gần nhất có thể nhặt. Kho đầy không tự đổi/tiêu hao món.
- Phản ứng ragdoll và cơ thể được bảo vệ theo mục XVI. Luật đồng đội ở 2v2/3v3 thiết kế sau.
### 3. Kiểm soát và thu hồi
- 30 giây từ lúc nhặt; thả/nhặt lại, tích lực, hồi máu và dùng utility không reset hoặc dừng. 10 giây cuối đếm ngược trên đầu.
- Qua vạch giữa mới kết thúc lượt kiểm soát. Ném sân mình không reset đồng hồ.
- Hết giới hạn kiểm soát: chuyển bóng tự do sang điểm nhặt phía đối phương.
- Bóng tự do không ai nhặt 8 giây hoặc ra ngoài sân 1 giây: chuyển sang bên đối diện người kiểm soát gần nhất. Nếu chưa ai nhặt, dùng bên được phân bóng đầu hiệp làm mốc.
- Điểm thu hồi an toàn trên sàn còn tồn tại; bóng không có sát thương. Điểm cách vạch giữa 4 m đã duyệt là mốc bố trí, cần kiểm tra hợp lệ khi shrink.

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
- Đợt đầu 15 giây, rồi mỗi 15 giây: một món mỗi bên; ba loại xác suất bằng nhau, loại/vị trí random độc lập.
- Tối đa hai món chưa nhặt mỗi bên; hết hạn sau 30 giây. Xóa hết hạn trước khi sinh; bên đủ hai món bỏ qua riêng bên đó.
- Chỉ sinh trên phần sân còn tồn tại, không chồng vật/người; không sinh khi chuẩn bị hoặc hiệp đã kết thúc.
### 2. Găng
- Bấm dùng tiêu hao món và giải phóng ô, cường hóa lần ném tiếp theo: tốc độ +30%, tích đầy 0,5 giây.
- Hiệu ứng giữ đến lần ném tiếp theo hoặc hết hiệp; hủy tích không làm mất hiệu ứng.
- Không cộng dồn găng; đang có hiệu ứng chờ thì không dùng găng thứ hai, giữ món. Dùng trước khi tích lực.
- Đề xuất thu hồi bóng không làm mất buff; HUD/VFX thể hiện buff chờ. Các chi tiết này chưa riêng được duyệt trong bảng cuối.
### 3. Glue
- Vùng tròn bán kính 2 m, tồn tại 5 giây. Q/E mở chọn theo tâm chuột; trái đặt, phải/Esc hủy. Đặt hợp lệ mới tiêu hao.
- Chỉ tâm cần nằm trên sân đối phương còn tồn tại; vùng có thể lấn vạch/mép, ảnh hưởng mọi người kể cả người dùng/đồng đội.
- Được di chuyển khi chọn. Đề xuất trạng thái chọn chặn thao tác ném bóng bằng chuột và báo màu khi tâm không hợp lệ; không tiêu hao nếu chưa đặt hợp lệ.
- Không gây sát thương; giảm 50% tốc đi bộ/sprint/crouch, cấm dash; jump được. Trên không không chịu keo, đáp xuống chịu lại.
- Dash vào keo bị dừng, không hoàn hồi chiêu. Chồng vùng không tăng mức chậm; mỗi vùng có thời gian riêng, chỉ tác dụng trên sàn còn tồn tại.
### 4. Hồi phục
- Dùng khi đứng/crouch yên, cả khi cầm bóng; 1,5 giây hồi 1 HP, tối đa 3. Đầy HP không bắt đầu/tiêu hao.
- Di chuyển/trúng bóng reset về 0, dừng hồi và giữ món; trúng bóng vẫn trừ HP. Bấm dùng lại mới bắt đầu lại; hoàn thành mới tiêu hao.
- Bắt đầu hồi hủy tích. Ném/jump/dash/dùng món khác hủy hồi trước rồi thực hiện hành động mới nếu hợp lệ; giữ món hồi.
- HP về 0 hoặc hiệp kết thúc thì không tiếp tục hồi. Đây là nguồn hồi HP duy nhất trong hiệp.

## VIII. Sân và shrink — đã chốt cho prototype
- Sân ban đầu 20 × 12 m, hai nửa trái/phải; biên ban đầu chặn người, vạch giữa chặn người trong mọi tư thế. Bóng được qua vạch giữa.
- Shrink lúc 60/100/140 giây, cảnh báo trước 3 giây. Hai lần đầu còn 70%/40% diện tích ban đầu, hai nửa thu đối xứng và giữ vạch giữa.
- Thu từ biên ngoài về vạch giữa và chiều sâu về trung tâm; để giữ tỷ lệ hình, mỗi chiều nhân căn bậc hai tỷ lệ diện tích.
- Sàn ngoài vùng mới biến mất; không tạo tường mới hoặc tự đẩy người vào. Người đang jump có thể quay về sàn còn lại; tự rơi xuống bị loại dù còn HP.
- Ngoại lệ đã chốt: ragdoll sau trúng bóng bị hất khỏi sân còn HP vẫn trở lại theo mục XVI.
- Đồ trên sàn mất bị xóa; glue chỉ tác dụng trên sàn còn lại; bóng đang bay tiếp tục bay, ra ngoài thì theo luật thu hồi.
- Shrink cuối loại mọi người còn sống, hiệp hòa; hủy respawn đang chờ vì hiệp đã kết thúc.

## IX. Máu và vòng đời hiệp — gameplay đã chốt, luồng màn hình cần thiết kế
- Đầu hiệp HP 3, stamina đầy, hồi chiêu sẵn sàng, sân đầy; xóa utility/buff/glue từ hiệp trước.
- Ngẫu nhiên bên nhận bóng hiệp 1; luân phiên qua mọi hiệp tiếp theo, gồm hiệp hòa. Nhân vật/ball theo điểm ở mục XIII.
- Chuẩn bị 3 giây; sau đó mới cho điều khiển và chạy đồng hồ gameplay.
- Trúng bóng hợp lệ trừ 1 HP và ragdoll; còn HP thì trở lại sau khoảng 4–5 giây với HP còn lại. 0 HP bị loại, chỉ trở lại hiệp sau.
- Hai bên bị loại cùng bước xử lý thì hòa. Bóng trúng → shrink → hồi máu là thứ tự sự kiện cùng thời điểm; kết thúc hiệp thì không xử lý thêm.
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
| Bóng tự do không ai nhặt | 8 giây; chuyển sang bên đối diện người kiểm soát gần nhất |
| Sprint | Stamina đủ chạy liên tục 3 giây; hồi từ cạn đến đầy trong 6 giây; bắt đầu hồi sau 1 giây ngừng sprint |
| Dash | Hồi chiêu 3 giây; khoảng cách còn phụ thuộc kích thước sân |
| Hồi phục | Đứng yên 1,5 giây để hồi 1 máu |
| Găng trợ lực | Tốc độ bóng tăng 30%; thời gian tích đầy giảm từ 1 giây còn 0,5 giây |
| Glue | Giảm tốc đi bộ/sprint 50%; vùng tồn tại 5 giây; bán kính cần thử theo kích thước sân |
| Spawn utility | Đợt đầu sau 15 giây; mỗi 15 giây có một đợt mới; 1 món mỗi bên mỗi đợt |
| Utility trên sân | Tối đa 2 món chưa nhặt mỗi bên; một món tồn tại tối đa 30 giây |
| Shrink | Các mốc 60/100/140 giây; hai lần đầu còn 70%/40% diện tích sân ban đầu |
| Cảnh báo shrink | Báo trước 3 giây |

Cần định nghĩa thêm thứ tự xử lý khi giới hạn số món, hết hạn đồ và spawn cùng thời điểm. Các giá trị tỷ lệ sân, tốc độ, khoảng nhặt và độ cao nằm ở mục XIII. Hai kiểu ném hiện tại không có quỹ đạo vòng cung.

## XIII. Tỷ lệ sân, camera và chuyển động — đã chốt cho prototype
Người dùng đã duyệt toàn bộ khối này cho prototype và điều chỉnh sau khi chơi thử. Các số đo là tỷ lệ thiết kế, không phải cam kết mô phỏng chính xác dodgeball thật.

| Hạng mục | Đề xuất |
|---|---|
| Sân ban đầu | Hình chữ nhật 20 × 12 m; hai nửa trái/phải, mỗi bên 10 × 12 m |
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
| Quỹ đạo hai loại | Đã chốt bay thẳng ở độ cao cố định theo loại: sệt thấp, bổng ngang thân; không có chế độ vòng cung |
| Nhặt | F trong 1,2 m; ưu tiên bóng khi tay trống, rồi utility gần nhất hợp lệ |
| Vùng glue | Bán kính 2 m; các hiệu ứng và thời gian theo các phần đã duyệt |

Hai loại sệt/bổng đã chốt quỹ đạo thẳng ở hai độ cao. Thời gian bay/đỉnh vòng cung cũ không còn áp dụng. Độ cao tâm bóng sệt 0,45 m và bổng 1,6 m đã được duyệt làm mốc thử, sẽ điều chỉnh sau khi chơi thử. Đề xuất hiệu ứng/bóng đổ phân biệt loại bóng.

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
- Chỉ nhặt vật ở nửa sân của mình. Nếu bóng đứng đúng vạch giữa, hai bên trong tầm có thể nhặt; hệ thống xử lý yêu cầu hợp lệ trước, không cho hai người cùng sở hữu bóng.
- Khi có nhiều vật trong tầm, ưu tiên bóng nếu chưa cầm bóng; tiếp theo utility gần nhất có thể nhặt. Kho đầy không tự tiêu hao/đổi món để nhặt.
- **Đã chốt:** giới hạn kiểm soát 30 giây bắt đầu khi nhặt bóng; thả/nhặt lại, tích lực, hồi máu và dùng utility không đặt lại hay dừng đồng hồ. 10 giây cuối hiện đếm ngược trên đầu người kiểm soát.
- Đã chốt ném qua vạch giữa kết thúc lượt kiểm soát. Ném lại sân mình không làm mới giới hạn 30 giây.
- Bóng tự do không được nhặt trong 8 giây: thu hồi và đưa sang điểm nhặt của bên đối diện bên kiểm soát gần nhất.
- Bóng rơi khỏi sân hoặc ra khỏi khu vực chơi: sau 1 giây thu hồi về cùng quy tắc. Nếu chưa ai từng nhặt, bên được phân bóng đầu hiệp là bên kiểm soát gần nhất.
- Điểm thu hồi nằm trên phần sân còn tồn tại. Bóng xuất hiện ở trạng thái tự do, không gây sát thương. Đề xuất dùng điểm cách vạch giữa 4 m đã duyệt, kiểm tra hợp lệ với sân hiện tại.

### 3. Tích lực và hành động
- Chỉ bắt đầu/duy trì tích lực khi đứng yên, đi bộ hoặc crouch.
- Chuyển sang sprint/jump/dash khi đang tích: hủy tích lực, giữ bóng; không tự ném khi thả nút cũ hoặc khi tiếp đất.
- Tích đầy không tự ném; có thể giữ đầy, nhưng đồng hồ kiểm soát vẫn chạy.
- Đề xuất hướng/điểm ngắm được cập nhật trong lúc tích và lấy theo con trỏ lúc thả nút. Độ cao tâm bóng sệt 0,45 m/bổng 1,6 m đã chốt cho prototype; không tự đổi loại theo tư thế.
- Đề xuất bóng thường không có sát thương vùng. Phương án cũ không knockback/stun đã được thay bằng yêu cầu ragdoll theo lực và cơ thể mới rơi từ trên trời ở mục XVI. Đã chốt bảo vệ khỏi sát thương từ lúc ragdoll đến khi đứng dậy và điều khiển lại; kết thúc bảo vệ ngay khi trả điều khiển. Xác cũ chỉ va chạm sàn/tường, không cản bóng hoặc người.
- **Đã chốt:** crouch né bổng, jump né sệt, đứng bình thường có thể trúng cả hai. Hai loại bay thẳng ở độ cao cố định; sệt chưa tiếp xúc sàn khi tấn công, chạm sàn thì mất sát thương. Găng tăng tốc 30% cho cả hai, không tăng sát thương.
- Chỉ một kiểu tích lực hoạt động tại một thời điểm; nút kiểu còn lại không tạo thêm bóng/cú ném.

### 4. Găng
- Bấm kích hoạt tiêu hao món và giải phóng ô; nhân vật có một hiệu ứng chờ cho lần ném hợp lệ tiếp theo.
- Hiệu ứng còn đến khi ném hoặc hiệp kết thúc; hủy tích lực không tiêu hao hiệu ứng. Đề xuất thu hồi bóng cũng không tiêu hao hiệu ứng.
- Không kích hoạt găng thứ hai khi đã có một hiệu ứng chờ; giữ lại món thứ hai, không cộng dồn.
- Kích hoạt găng trước khi bắt đầu tích lực; không dùng găng khi đang tích.
- Đề xuất HUD và hiệu ứng trên nhân vật/bóng thể hiện găng đang chờ dùng.

### 5. Glue
- **Đã chốt:** bấm sử dụng glue mở vùng chọn hình tròn có chuột làm tâm; bấm chuột để tạo vùng tại sân đối phương. Khi xác nhận hợp lệ, tạo vùng 5 giây. Bỏ phương án tự ném projectile bay 0,6 giây trước đây.
- **Đã chốt:** chỉ tâm phải trên phần sân đối phương còn tồn tại; vòng tròn được lấn qua vạch giữa hoặc mép sân.
- Đã chốt chuột trái xác nhận, chuột phải/Esc hủy; được di chuyển lúc chọn, chỉ đặt hợp lệ mới tiêu hao. Đề xuất tâm không hợp lệ có màu cảnh báo và trạng thái chọn chặn ném bóng; xem mục XV.
- Đã chốt glue không gây sát thương, giảm 50% tốc đi bộ/sprint/crouch.
- Đang trên không không chịu keo; đáp xuống vùng keo thì chịu hiệu ứng lại. Jump không miễn sát thương bóng.
- Đang dash mà vào vùng keo: dừng dash; không hoàn lại hồi chiêu.
- Nhiều vùng keo chồng nhau không làm chậm hơn 50%; mỗi vùng giữ thời gian tồn tại riêng.
- Hiệu ứng chỉ tồn tại trên phần sàn còn lại sau shrink.

### 6. Hồi phục và hành động khác
- Cho hồi khi đứng/crouch yên và cả khi đang giữ bóng; vẫn chạy đồng hồ giữ bóng.
- HP đã đầy 3: không bắt đầu hồi và không tiêu hao món.
- Bắt đầu hồi hủy tích lực đang chuẩn bị. Muốn ném, dùng utility khác, jump hoặc dash thì hủy hồi trước và thực hiện hành động mới nếu hợp lệ; món hồi giữ lại.
- Các luật reset/dừng khi di chuyển hoặc trúng bóng, bấm dùng lại và tiêu hao khi thành công theo phần đã chốt.

### 7. Sân và shrink
- Ban đầu biên ngoài sân chặn di chuyển, vạch giữa chặn người trong mọi tư thế; bóng và đồ ném có thể đi qua vạch giữa.
- Hai nửa thu đối xứng: thu chiều rộng từ biên ngoài về vạch giữa, thu chiều sâu về trung tâm; vẫn là hai hình chữ nhật giữ cùng vạch giữa.
- Tỷ lệ 70%/40% là diện tích so với sân ban đầu; mỗi chiều của từng nửa nhân căn bậc hai của tỷ lệ tương ứng.
- Không tạo tường tại biên mới hoặc tự đẩy người vào vùng còn sàn.
- Đề xuất khi sàn mất, người đang jump có thể quay vào và tiếp đất trên sàn còn lại; tự rơi xuống thì bị loại. Đã chốt ngoại lệ: ragdoll bị hất khỏi sân khi còn HP vẫn được trở lại. Shrink 3 kết thúc hiệp, loại mọi người còn sống; đề xuất hủy mọi lượt respawn đang chờ để không tiếp tục hiệp.
- Đồ nhặt nằm trên phần sàn mất bị xóa; vùng keo chỉ tác dụng trên sàn còn lại; bóng còn bay tiếp tục bay, nếu rơi khỏi sân thì theo luật thu hồi.

### 8. Đợt utility
- Ba loại có xác suất bằng nhau, mỗi bên random độc lập loại/vị trí; cùng lịch đã duyệt.
- Sinh trong phần sân còn tồn tại, không chồng vật thể hay ngay dưới nhân vật.
- Đồ hết hạn được xóa trước khi xét đợt sinh mới. Bên đã có đủ 2 món trên sân thì bỏ qua món mới của bên đó; bên kia vẫn được sinh nếu còn chỗ.
- Không sinh thêm khi hiệp đã kết thúc hoặc trong thời gian chuẩn bị.

Quy tắc trên không quyết định phím điều khiển, UI/menu, networking, mất kết nối hoặc art. Các khối đó cần thiết kế tiếp sau khi chốt gameplay.

## XV. Điều khiển bàn phím/chuột — đã chốt; một số phản hồi glue còn đề xuất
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

Glue dùng trạng thái chọn vị trí riêng; các quy tắc đã duyệt và đề xuất phụ:
1. Q/E tại ô glue mở vòng tròn bám theo chuột.
2. Đã chốt chuột trái xác nhận đặt; chuột phải/Esc hủy. Đề xuất không kích hoạt ném bóng bằng chuột trong trạng thái chọn.
3. Chưa xác nhận thì giữ món và ô vẫn bị chiếm. Đặt hợp lệ mới tiêu hao và giải phóng ô.
4. Người chơi vẫn có thể di chuyển khi chọn; các đồng hồ tiếp tục chạy. Bị loại hoặc hết hiệp hủy chọn.
5. Tâm phải trên sân đối phương còn tồn tại; không đặt hợp lệ thì không tiêu hao. Đề xuất vòng chọn báo màu không hợp lệ.
6. Phần vòng tròn lấn sang sân mình ảnh hưởng cả người dùng/đồng đội theo luật glue đã chốt. Phần ngoài sàn không có người đứng để chịu hiệu ứng.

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
- Còn HP nhưng ragdoll bị hất khỏi sân: vẫn respawn với HP còn lại. Đây là ngoại lệ của luật rơi khỏi sân, không tự bỏ luật người tự rơi do shrink bị loại.
- Tổng thời gian từ trúng bóng đến điều khiển lại khoảng 4–5 giây, gồm chờ xem ragdoll, cơ thể mới rơi và đứng dậy. Không chờ xác cũ dừng hẳn làm điều kiện bắt buộc.
- Yêu cầu này thay thế đề xuất cũ không có knockback/stun. Sát thương bóng cố định 1 điểm không thay đổi; lực hất không làm tăng sát thương.
- Được bảo vệ khỏi sát thương từ lúc bị trúng và chuyển ragdoll đến khi cơ thể mới đứng dậy và trả điều khiển. Không có thời gian bảo vệ bổ sung sau khi điều khiển lại.
- Xác ragdoll cũ chỉ va chạm sàn/tường để giữ chuyển động vật lý, không cản bóng hoặc người chơi.
- Đã chốt bộ chi tiết bổ sung cho prototype: giữ utility/buff/stamina, không reset do thay cơ thể; hồi chiêu tiếp tục chạy. Đối phương vẫn chơi và các đồng hồ/shrink vẫn chạy trong khoảng 4–5 giây.
- Bóng đi xuyên cơ thể đang được bảo vệ, không mất sát thương vì chạm cơ thể này.
- Điểm thả là trung tâm phần nửa sân còn tồn tại. Hiệp kết thúc thì hủy respawn.
- Cơ thể mới không mất HP vì tiếp đất/nảy. Nếu lệch khỏi sân trước khi đứng dậy, đưa về điểm an toàn để hoàn tất respawn.

### 2. Chi tiết trình bày và kỹ thuật còn đề xuất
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
3. Trung tâm để thả lấy phần sân còn tồn tại. Nếu hiệp kết thúc (kể cả shrink cuối), hủy quá trình trở lại.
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
| Khi hồi phục | Thanh tiến trình 1,5 giây của mình; phản hồi khi bị ngắt, món vẫn còn |
| Khi ragdoll/trở lại | Thông báo mình đang trở lại, thời gian còn lại; báo rõ kết thúc bảo vệ khi trả điều khiển |
| Khi chọn glue | Vòng bán kính 2 m theo chuột, báo tâm hợp lệ/không hợp lệ; hướng dẫn trái đặt, phải/Esc hủy |
| Khi sắp shrink | Đếm ngược 3 giây và phần sàn sắp mất được đánh dấu, có âm thanh cảnh báo |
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
- Bối cảnh sân thể thao trong nhà. Kích thước sân, camera, sàn mất khi shrink và cơ thể rơi xuống respawn giữ nguyên các luật đã chốt.
- Ragdoll cần cảm giác vật lý, hài hước và dễ thương.

### 2. Cách thể hiện prototype đề xuất
| Thành phần | Prototype |
|---|---|
| Nhân vật điều khiển | Capsule/khối đơn giản, màu khác nhau cho hai bên |
| Ragdoll | Khi đến milestone ragdoll, ghép thân/tay/chân bằng khối đơn giản có liên kết vật lý để thử lực và chuyển động |
| Đứng dậy | Chuyển từ cơ thể vật lý sang trạng thái điều khiển bằng cách đơn giản; animation đứng dậy hoàn chỉnh để sau |
| Bóng | Sphere, phân biệt hai loại khi đã ném bằng màu/hiệu ứng tạm |
| Sàn | Các khối/tấm sàn có thể bỏ theo shrink; vạch giữa và biên rõ |
| Nhà thi đấu | Chỉ bố trí tường/khung đơn giản khi cần đọc biên; chưa dựng môi trường chi tiết |
| Utilities | Khối/icon khác nhau cho găng, glue và hồi phục |
| HUD/VFX/SFX | Dùng hình/hiệu ứng/âm tạm đủ phân biệt trạng thái để thử gameplay |

### 3. Hướng art về sau — đề xuất
- Hình khối tròn, dễ thương, tay/chân dễ đọc, màu rõ ở camera trên cao; mức độ giống phong cách tham khảo sẽ chọn khi bắt đầu thiết kế model.
- Dùng một model nền/rig chung cho hai bên, khác màu trang phục/dấu hiệu đội; chưa làm hệ thống tùy biến ở bản đầu.
- Nhà thi đấu cách điệu; đề xuất sàn đấu ghép tấm trên khoảng trống để việc sàn biến mất và rơi bị loại có hình ảnh rõ.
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
| M4 — Vòng đấu hoàn chỉnh | Utility, shrink, hiệp và trận | Kho/spawn/heal/glue/găng đúng; round reset, hòa và tối đa 5 hiệp đúng |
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

