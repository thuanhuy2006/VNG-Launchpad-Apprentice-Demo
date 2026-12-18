# Thiết kế: tái hiện Maze Out! – Tap Puzzle

Trạng thái: **đã duyệt** · 2026-12-15 · cập nhật cùng ngày theo mục 2 của đề bài

## Mục đích

Bài nộp vòng Builder của VNG Launchpad Apprentice. Người chấm mở một link, chơi hết 5 màn trong vài phút và thấy cơ chế mượt, dễ hiểu: nhìn ra thứ tự, chạm, mũi tên trườn đi. Luật chơi và nhịp độ khó theo game mẫu; từng bàn do công cụ của dự án sinh ra, không chép bàn của game mẫu.

## Yêu cầu của đề bài

Mục 2, "Làm gì":

1. **Cơ chế chính chơi được:** đúng luật của game đã chọn, có thắng, có thua, có nút chơi lại. Không cần đồ họa đẹp, khối màu đơn giản là đủ. Cảm giác điều khiển phải mượt.
2. **5 màn độ khó tăng dần:** màn 1 người mới chơi hiểu ngay, màn 5 phải suy nghĩ thật sự.
3. **Dữ liệu màn tách khỏi code:** mỗi màn là một file hoặc một bản ghi dữ liệu. Thêm màn thứ 6 thì không phải sửa code.
4. **Engine nào cũng được,** miễn người chấm chơi được.
5. **Điểm cộng:** công cụ tự kiểm một màn có giải được không, hoặc tìm số bước tối thiểu để giải.

Mục 3, "Nộp gì": bản chơi được (link web hoặc APK), repo công khai, nhật ký AI 5–15 dòng, README một trang trả lời 4 câu, video 1 phút (không bắt buộc).

**Còn thiếu từ đề bài:** mục 1, nội dung 4 câu của README và hạn nộp.

## Game gốc hoạt động thế nào

Thấy trực tiếp trong [trang App Store](https://apps.apple.com/us/app/maze-out-tap-puzzle/id6762192889) và [video màn 1–20](https://www.youtube.com/watch?v=e45Uv_THi6A):

- Mũi tên là đường gấp khúc trên lưới điểm. Khi thoát, thân trườn theo đầu và để lại vệt cầu vồng.
- HUD có đồng hồ đếm ngược (3:00 ở các màn đầu), 3 tim, nút quay lại, nút tạm dừng, 4 booster mỗi loại 3 lượt.
- Màn sau có vật cản, ví dụ khối đếm số; mô tả cửa hàng còn nêu mũi tên nối nhau, góc và ống.

Người chơi kể trong đánh giá: chạm nhầm thì mất tim, và game hay nhận nhầm mũi tên ở cạnh.

Suy đoán, chưa thấy tận mắt: mũi tên bị chặn sẽ nảy lại; booster bóng đèn là gợi ý.

## Phạm vi

**Làm:** cơ chế chính, đồng hồ, 3 tim, gợi ý 3 lượt mỗi lần chơi, thắng/thua/chơi lại/màn tiếp theo, tạm dừng, chọn màn, lưu màn đã mở, hiệu ứng và âm thanh, hướng dẫn ở màn 1, **công cụ sinh màn theo độ khó (trọng tâm)**, công cụ kiểm tra màn trong Editor (điểm cộng).

**Cơ chế thêm theo yêu cầu người dùng:** mũi tên đi chéo (2026-12-16), cổng dịch chuyển một chiều (2026-12-18). Cơ chế khác: người dùng sẽ báo sau.

**Không làm:** coin, shop, quảng cáo, năng lượng, sự kiện, nhân vật, tài khoản, 3 booster còn lại, zoom bàn chơi.

**Thất bại nếu:** link không mở được trên điện thoại, có màn không giải được, thêm màn phải sửa code, hoặc chạm đúng mà game nhận sai.

## Luật chi tiết

| Tình huống | Kết quả |
|---|---|
| Ấn giữ một mũi tên | Hiện tia xanh nhạt thẳng từ đầu mũi tên ra ngoài màn hình, kể cả khi bị chặn. Mũi tên chưa đi |
| Thả tay | Mũi tên đang ngắm đi, theo các dòng dưới |
| Trượt ngón ra xa hơn 1 ô rồi thả | Huỷ, không trừ tim. Trượt lại gần thì ngắm tiếp |
| Chạm mũi tên có đường thẳng phía trước trống tới mép | Thoát. Ô được giải phóng ngay, chạm mũi tên kế tiếp được liền |
| Chạm mũi tên bị chặn | Chuyển đỏ, lao tới đập vào vật cản, lắc rồi lùi về. Trừ 1 tim |
| Đường ra chéo đi qua điểm có mũi tên, hoặc cắt ngang thân chéo của mũi tên khác | Bị chặn |
| Đường ra chéo lách qua khe giữa hai điểm kề nhau | Không bị chặn |
| Chạm mũi tên đang diễn hoạt | Bỏ qua |
| Chạm cách mọi mũi tên quá 0,6 ô | Bỏ qua, không trừ tim |
| Chạm giữa hai mũi tên, chênh khoảng cách dưới 0,1 ô | Bỏ qua, không trừ tim (cải tiến so với game gốc) |
| Mũi tên cuối thoát | Thắng ngay khi chạm, đồng hồ dừng |
| Tim về 0 hoặc giờ về 0 | Thua, hiện lý do và nút chơi lại |
| Bấm gợi ý | Nhấp nháy một mũi tên thoát được, trừ 1 lượt |
| Tạm dừng, đổi tab, mất focus | Đồng hồ dừng, không nhận chạm |

Đồng hồ chạy ngay khi bàn hiện ra. Thắng màn N mở màn N+1; thắng màn cuối hiện màn hình hoàn thành.

### Hoàn thành và sang màn tiếp theo

Gỡ hết bàn thì pháo hoa bắn lên từ đáy màn hình, 0,9 giây sau chữ "Cleared!" bật ra, rồi tới nút màn kế. Nút chơi lại hiện ở đáy màn hình sau đó 1 giây để tránh ấn nhầm; ở màn cuối nó hiện ngay. Lúc đang chơi cả hai nút đều ẩn. Chơi lại hoặc sang màn thì pháo hoa dừng ngay. Pháo hoa vẽ bằng `LineRenderer` như các tia sáng khác, cỡ tính theo màn hình nên bàn to hay nhỏ đều như nhau.

Chữ "Cleared!" mỗi chữ một màu, viền xanh đậm, bật ra lần lượt rồi đung đưa nhẹ (`BouncyText`). Mỗi quả pháo nổ một tiếng với cao độ ngẫu nhiên, lúc chữ hiện thì có đoạn nhạc thắng 3 giây cùng giọng với các nốt combo. Cả hai tiếng đều tổng hợp bằng công thức.

Mọi chữ trong game dùng `Fonts/GameFont.asset`: vẽ sẵn các ký tự ASCII, không tự thêm chữ lúc chạy. Không dùng font mặc định của TextMeshPro, vì nó tự ghi lại file của mình và đã từng làm mất chữ. Cần ký tự khác (ví dụ tiếng Việt) thì phải tạo lại font.

Nút sang màn kế là nút mũi tên xanh lá, to, nằm giữa màn hình ngay dưới chữ "Cleared!"; nút chơi lại nhỏ hơn, ở đáy màn hình. Ở màn cuối nút này ẩn, chỉ còn nút chơi lại, vẫn ở đáy. Bàn mở thử từ công cụ sinh màn không có màn kế nên cũng ẩn.

### Chuỗi (combo)

Thêm theo yêu cầu người dùng, chỉ để tăng cảm giác, không đổi luật thắng thua.

- Mỗi mũi tên thoát cách mũi tên trước dưới 2 giây thì chuỗi tăng 1 (`Combo Window` trong `GameController`).
- Từ chuỗi 2 hiện số `x2`, `x3`… ở đầu màn hình, kèm thanh thời gian rút dần. Cứ 3 mũi tên đổi màu một lần, tia sáng ở mũi tên cũng to dần.
- Mỗi mũi tên thoát kêu một nốt, cao dần theo thang ngũ cung tới chuỗi 9, sau đó đi xuống rồi lên lại trong 5 nốt cao nhất để không lặp mãi một nốt; nốt càng cao càng nhỏ tiếng. Mũi tên bị chặn kêu một tiếng bụp trầm lúc va chạm. Các tiếng đều bật lên mềm và ít âm cao để nghe lâu không mệt. Hai file trong `Audio/` được tổng hợp bằng công thức (sóng sin tắt dần), không lấy từ nguồn ngoài.
- Chạm sai, hết thời gian hoặc chơi lại thì mất chuỗi. Chạm vào chỗ trống không mất.

## Màn chơi

Theo nhịp game mẫu: màn 1–4 nhiều mũi tên dần lên, màn 5 khó hẳn. Công cụ sinh ra các bàn ứng viên, người dùng xem và chọn bàn đưa vào game.

**Cách lưu:** mỗi màn là một file JSON trong `Resources/Levels/`, đặt tên `level_NN.json`, định dạng ghi trong `CLAUDE.md`. Game tự đọc mọi file theo thứ tự tên, nên thêm màn 6 chỉ là thêm `level_06.json`. Lưới chọn màn, nút Next và màn hình hoàn thành đều lấy số màn từ đây.

**Lưu tiến trình:** game chỉ nhớ người chơi đang ở màn nào (`Progress`, PlayerPrefs khoá `mazeout.level`; trên web là bộ nhớ của trình duyệt). Mở lại game thì vào đúng màn đó với bàn đầy đủ, không nhớ các mũi tên đã gỡ. Gỡ xong bàn là lưu ngay màn kế, không đợi bấm nút. Xong màn cuối thì lần sau bắt đầu lại từ màn 1. Bàn mở thử từ công cụ sinh màn không được lưu. Game cũng nhớ màn xa nhất từng mở (khoá `mazeout.level.reached`), để chơi lại màn cũ không khoá các màn sau. Xoá tiến trình khi thử: menu `MazeOut > Clear Saved Progress`.

**Màn hình bắt đầu:** mở game là thấy màn hình trắng phủ lên bàn: tên game chữ nhiều màu, dòng hướng dẫn ngắn, nút Play tròn màu xanh lá phập phồng, dòng `Level N` cho biết nút Play mở màn nào, và một nút tròn cho mỗi file màn. Màn đã tới thì mở (màn đang chơi xanh lá, còn lại xanh dương), màn chưa tới thì xám và khoá. Bấm nút thì màn hình mờ đi trong 0,3 giây và chạm lên bàn được ngay. Bàn mở thử từ công cụ sinh màn bỏ qua màn hình này. Màn hình nằm trên canvas riêng `Start Screen` trong `Main.unity`, dựng bằng menu `MazeOut > Build Start Screen`.

## Công cụ kiểm tra màn (điểm cộng)

Menu `MazeOut > Check Levels`: kiểm tra cả một thư mục màn một lượt. Màn hỏng nằm trên đầu bảng, bấm tiêu đề cột để sắp xếp, có nút lọc màn hỏng và xuất CSV.

| Cột | Ý nghĩa |
|---|---|
| Min taps | Số lần chạm tối thiểu để giải |
| Rounds | Số lượt nếu mỗi lượt gỡ hết mũi tên đang thoát được; càng gần Min taps thì càng ít thứ tự gỡ đúng |
| Free | Số mũi tên thoát được ngay từ đầu; càng ít càng khó tìm nước đi đầu |
| Win rate | Tỉ lệ thắng mô phỏng, xem mục dưới |
| Sec / tap | Thời gian giới hạn chia cho Min taps |

Chọn một màn thì bên phải hiện lời giải từng chạm, kéo thanh trượt để xem. Màn không giải được thì dừng ở chỗ kẹt và tô đỏ các mũi tên chờ nhau.

**Vì sao biết chắc giải được hay không.** Gỡ một mũi tên chỉ làm bàn trống thêm, nên mũi tên đang thoát được thì không bao giờ mất đường ra. Vì vậy cứ gỡ mọi mũi tên thoát được cho tới khi hết: bàn trống là giải được, còn sót là chắc chắn không giải được, không cần thử thứ tự khác.

**Vì sao đó là số chạm tối thiểu.** Mỗi lần chạm gỡ nhiều nhất một mũi tên, nên `n` mũi tên cần ít nhất `n` lần chạm. Lời giải tìm được dùng đúng `n` lần, nên không thể ít hơn. Với luật hiện tại, số này luôn bằng số mũi tên; độ khó nằm ở cột Rounds và Win rate.

**Vì sao bị kẹt.** Mỗi mũi tên sót lại đều bị một mũi tên sót lại khác chặn. Đi theo "ai chặn ai" thì chắc chắn quay về chỗ cũ, tạo thành vòng `A > B > A`. Công cụ báo đúng vòng đó.

**Đã kiểm chứng:** một test so bộ giải với cách thử mọi thứ tự gỡ (tìm theo chiều rộng) trên 800 bàn nhỏ ngẫu nhiên, có cả bàn không giải được. Test tự động cũng chạy bộ giải trên mọi file màn của game.

**Chạy không cần mở cửa sổ,** cho máy build (đóng Editor trước):

```
Unity -batchmode -projectPath . -executeMethod MazeOut.Editor.LevelCheckCommand.Run [-levels <thư mục>] [-report <file.csv>]
```

Mã thoát: 0 là mọi màn đều tốt, 1 là có màn hỏng, 2 là không có màn nào hoặc có lỗi khi chạy.

## Công cụ sinh màn

Menu `MazeOut > Level Generator` trong Editor. Chỉnh thông số, bấm Generate, xem 3 bàn khớp nhất kèm số đo, bấm Play để chơi thử hoặc Save để ghi `level_NN.json`. File màn giữ luôn thông số và seed, nên bấm Edit recipe là chỉnh tiếp được.

### Cách sinh, luôn giải được

Mỗi mũi tên là một nút trong đồ thị "ai chờ ai": A chờ B khi B nằm trên đường ra của A. Bàn giải được khi và chỉ khi đồ thị **không có vòng**, nên công cụ chỉ đặt mũi tên nào không tạo ra vòng.

Sinh bàn có ba bước:

1. **Đặt mũi tên** cho tới khi đủ số lượng, phủ khoảng 70% bàn. Khi còn chỗ, mũi tên mới phải có đường ra trống. Khi bàn đã chật, nó được phép bị chặn sẵn, miễn không tạo vòng.
2. **Lấp kín mọi ô.** Chọn một ô trống, cho một mũi tên cạnh đó vươn đầu hoặc đuôi vào. Nếu không có đầu hay đuôi nào ở gần, một mũi tên nhả bớt một đầu để lấy ô đó; ô trống nhờ vậy di chuyển tới chỗ khác lấp được. Bước nào tạo vòng thì huỷ. Các lựa chọn được bốc theo xác suất, ưu tiên mũi tên ngắn, nhả ít ô, và hợp với Complexity, Diagonals. Lấp càng lâu chưa xong thì ưu tiên càng nhạt dần để khỏi kẹt.

Nếu chưa kín sau 40 lượt mỗi ô thì làm lại từ đầu, tối đa 25 lần. Bàn trả về luôn kín 100% và giải được.

3. **Tinh chỉnh** (luyện kim mô phỏng) cho tới khi bàn khó và ngoằn ngoèo đúng mức đã chọn.

### Tinh chỉnh độ khó

Mỗi bước thử một thay đổi nhỏ: quay ngược một mũi tên, cho nó lấy bớt ô của mũi tên bên cạnh, hoặc gập lại chính nó. Bàn vì vậy luôn kín và giữ nguyên số mũi tên. Thay đổi nào tạo vòng thì huỷ. Thay đổi còn lại được chấm bằng "năng lượng", tức khoảng cách tới mục tiêu:

`E = |R − R*| + |Σ sᵢ²/n − n/R*| + 0,15 · (lệch số chỗ rẽ + lệch số bước chéo + phần mũi tên quá dài)`

với `n` là số mũi tên, `R` là số lượt, `sᵢ` là số mũi tên thoát được ở lượt `i`. Phần thứ hai giữ cho các lượt đều nhau, không dồn hết mũi tên dễ vào lượt đầu.

Thay đổi làm E giảm thì nhận. Làm E tăng `ΔE` thì vẫn nhận với xác suất `e^(−ΔE/T)`, để không kẹt ở bàn nửa vời. `T` giảm dần từ 1,5 xuống 0,05, tối đa 2.000 bước mỗi mũi tên, và dừng sớm khi đã đạt.

**Difficulty** quyết định số lượt mục tiêu: `R* = 1 + (n − 1) · d^1,5`

- Difficulty 0: `R* = 1`, gần như mũi tên nào cũng thoát được ngay.
- Difficulty 100: `R* = n`, mỗi lượt đúng **một** mũi tên thoát được, nên chỉ có một thứ tự gỡ đúng.

**Complexity** quyết định tỉ lệ ô bên trong thân mà mũi tên rẽ: `0,25 + 0,6·c`. Bàn kín chỉ đi được từ khoảng 0,2 đến 0,9.

| Thông số | Tác dụng | Trong công thức |
|---|---|---|
| Arrows | Đúng số mũi tên này, tính cả mũi tên vẽ tay | n, trong khoảng số ô/10 đến số ô/3 (bàn có hình: xem mục dưới). Ít hơn thì mũi tên quá dài, không lấp kín nổi |
| Difficulty (0–100) | Mũi tên chặn nhau nhiều hay ít | d = Difficulty/100, xem trên |
| Complexity (0–100) | Thân thẳng hay ngoằn ngoèo | c = Complexity/100, xem trên. Ở bước 1 và 2, xác suất rẽ mỗi bước = 0,1 + 0,5·c |
| Diagonals (0–100) | Tỉ lệ bước đi chéo, 0 là tắt | Xác suất chọn hướng chéo. Tỉ lệ thật thấp hơn, vì bàn kín cần cả bước thẳng |
| Width, Height, Time | Kích thước bàn (tối đa 30×40), giây | |
| Portals (0–12) | Số cổng vào | Đặt trước khi sinh mũi tên, mỗi cổng vào có sẵn một mũi tên ngắm vào; số lượt = số mũi tên bay qua |
| Shared exits (0–100) | Cổng vào dùng chung cổng ra | Xác suất một cổng vào mới dẫn tới cổng ra đã có |
| Mechanics | `portals` tự thêm khi có cổng | Lấy từ `Mechanics.Known` |
| Seed, Boards to try | Lặp lại kết quả, đổi thời gian lấy chất lượng | Thử các seed liên tiếp, giữ bàn có số lượt gần `R*` nhất, dừng khi đủ 3 bàn khớp |

### Bàn có hình và mũi tên vẽ tay

Game mẫu có những bàn hình tròn, bậc thang. Phần **Board** của cửa sổ cho làm bàn kiểu đó theo hai lớp, công cụ lo phần còn lại:

1. **Hình của bàn.** Chọn hình có sẵn (Circle, Diamond, Heart, Ring, Cross, Stairs), đọc từ ảnh PNG/JPG, hoặc tự tô từng ô (Paint shape). Hình có sẵn là công thức trên toạ độ −1 đến 1 nên co giãn theo cỡ bàn. Với ảnh, ô nào được hình phủ từ một nửa trở lên thì thuộc bàn.
2. **Mũi tên đặt sẵn.** Kéo chuột từ đuôi tới đầu (Draw arrows). Mặc định chúng được giữ nguyên từng ô. Bật **Extend my arrows** thì công cụ được nối dài phần đuôi, nên chỉ cần vẽ phần đầu.

Luật chơi không đổi: ngoài hình chỉ là khoảng trống, mũi tên bay qua được, và vẫn bị chặn nếu phía bên kia có mũi tên khác. Vì vậy bộ giải và điều kiện "không có vòng" dùng y như cũ. Mũi tên vẽ tay được đặt lên bàn trước tiên, mọi mũi tên sinh sau không được tạo vòng với chúng.

Công cụ từ chối ngay, kèm lý do, khi:

- Mũi tên vẽ tay chồng nhau, tự chặn mình, hoặc chặn nhau thành vòng.
- Có ô đứng lẻ, vì mũi tên ngắn nhất cũng cần hai ô. Ô đó được tô đỏ.

**Số mũi tên tối thiểu** có thêm điều kiện bàn cờ: tô các ô xen kẽ đen trắng. Bước thẳng luôn đổi màu, nên một mũi tên phủ hai màu lệch nhau tối đa 1 ô. Một mảng liền có `đen − trắng = k` thì cần ít nhất `|k|` mũi tên. Ví dụ hình thoi 7×7 có 25 ô cần ít nhất 7 mũi tên. Có mũi tên chéo thì bỏ điều kiện này. Mỗi mảng rời cũng cần ít nhất một mũi tên riêng.

Đây là điều kiện cần, chưa đủ: vẫn có hình không lấp kín nổi, ví dụ dấu cộng 5 ô. Khi 25 seed đầu đều hỏng, công cụ dừng và tô đỏ những ô còn trống để người dùng sửa.

Đo trên 6 hình × 3 cỡ bàn (9×11 đến 24×30), mỗi mức 10 bàn: lấp kín 100%, trừ bàn 24×30 có chéo với số mũi tên tối đa (Cross 8/10, Stairs 5/10).

### Đo độ khó bằng xác suất

Người chơi mô phỏng có 3 tim. Mỗi lần chạm, với xác suất ε = 0,25 họ chọn bừa một mũi tên bất kỳ, còn lại chọn đúng một mũi tên thoát được. Chọn trúng mũi tên bị chặn thì mất tim. Chơi thử 300 ván, tỉ lệ ván thắng là **Win rate**: càng thấp càng khó.

Win rate chỉ để tham khảo, công cụ không nhắm theo nó. Nó giảm theo cả độ khó lẫn số mũi tên, nên từ khoảng 40 mũi tên thì hầu như luôn gần 0.

Đo trên bàn từ 5×6 đến 20×28, tối đa 20 seed mỗi mức, bàn nào cũng kín và giải được. Difficulty 25–75 luôn khớp đúng số lượt. Difficulty 100 ở các bàn chữ nhật thường dùng khớp từ 95% số seed trở lên. Hình thoi và bàn có sẵn mũi tên vẽ tay khó hơn (25–60%), nhưng thử vài seed là có. Mật độ mũi tên tối đa (14×19, 88 mũi tên) có thể lệch 1–3 lượt.

Win rate là thước đo để so các màn với nhau, **không phải** dự đoán tỉ lệ thắng của người thật. Nó chưa tính đồng hồ và việc mắt người bị rối. Sau khi người thật chơi thử thì chỉnh lại.

### Năm màn đầu tiên

Do công cụ sinh, đều dùng seed 1; người dùng chọn bàn cuối cùng. Win đo bằng 1.000 ván.

| Màn | Lưới | Mũi tên | Difficulty | Complexity | Diagonals | Lượt | Mở sẵn | Win |
|---|---|---|---|---|---|---|---|---|
| 1 | 5×6 | 5 | 10 | 20 | 0 | 1 | 5 | 100% |
| 2 | 7×9 | 10 | 25 | 35 | 15 | 2 | 5 | 93% |
| 3 | 9×12 | 16 | 40 | 45 | 25 | 5 | 4 | 54% |
| 4 | 11×15 | 24 | 60 | 50 | 30 | 12 | 3 | 11% |
| 5 | 14×19 | 40 | 100 | 60 | 30 | 40 | 1 | 0% |

Màn 1 mở sẵn cả 5 mũi tên để người mới chỉ cần học cách chạm. Màn 5 mỗi lúc chỉ một mũi tên thoát được.

Camera tự thu nhỏ để thấy cả bàn. Trên điện thoại rộng 360px, một ô của màn 5 còn khoảng 22px; bàn 20×28 còn 16px, 30×40 còn 11px, khó chạm nếu không có zoom.

### Khi có cơ chế mới

Mỗi cơ chế phải khai báo đủ 4 phần: tên trong `Mechanics.Known` cùng dữ liệu JSON của nó, luật trong `Board`, cách bộ giải xử lý, và núm xác suất trong công cụ sinh. Cơ chế nào làm bàn **bớt** trống sau một nước đi sẽ phá vỡ tính "không có ngõ cụt", khi đó bộ giải phải đổi sang tìm kiếm.

### Mũi tên đi chéo

- **Dữ liệu:** thêm 4 bước `Q` ↖, `E` ↗, `Z` ↙, `C` ↘, trộn được với `U D L R` trong cùng một mũi tên.
- **Luật:** hai đoạn chéo có thể cắt nhau giữa 4 điểm mà không chung điểm nào, nên `Board` ghi thêm ô vuông nào đang có đoạn chéo. File màn không được để hai thân cắt nhau.
- **Bộ giải:** gỡ mũi tên vẫn chỉ làm bàn trống thêm, nên vẫn không có ngõ cụt và vẫn gỡ tham lam được.
- **Công cụ sinh:** thông số Diagonals ở bảng trên.

### Cổng dịch chuyển

Thêm ngày 2026-12-18 theo yêu cầu người dùng.

- **Dữ liệu:** `"portals"` trong `mechanics`, mảng `portals` gồm cổng ra và các cổng vào của nó (xem CLAUDE.md). Mỗi cổng chiếm một ô.
- **Luật:** đường bay đi thẳng; gặp cổng vào đúng phía miệng (cổng chéo chỉ nhận mũi tên chéo, cổng thẳng chỉ nhận mũi tên thẳng) và còn lượt thì nhảy sang cổng ra, bay tiếp theo hướng miệng cổng ra. Mọi phía khác, cổng ra, và cổng hết lượt đều là tường (`Board.Wall`). Thoát qua cổng trừ 1 lượt mỗi cổng vào đã đi qua; nảy lại không trừ. Đường bay dùng chung một hàm (`PortalLayout.Trace`) cho `Board`, công cụ sinh và bước tinh chỉnh.
- **Bộ giải:** vẫn gỡ tham lam, vẫn chính xác. Đường bay của mỗi mũi tên chỉ phụ thuộc cổng, không phụ thuộc thứ tự gỡ, nên mỗi cổng vào luôn được đúng những mũi tên đó dùng. Đủ lượt thì thứ tự không quan trọng; thiếu lượt thì không thứ tự nào cứu được. Chỗ kẹt có thể là vòng mũi tên chờ nhau, hoặc một mũi tên đâm vào cổng không qua được.
- **Công cụ sinh:** đặt cổng trước, cách nhau ít nhất một ô và không để ô nào bị cô lập. Miệng cổng ra quay về phía không có cổng khác; miệng cổng vào quay về hai ô trống, nơi đặt một mũi tên ngắn ngắm vào (giữ nguyên đầu khi tinh chỉnh). Mũi tên còn lại xếp quanh cổng và không được chĩa vào tường. Cuối cùng số lượt của mỗi cổng vào = số mũi tên bay qua nó. Trên bàn 8×10 với 16 mũi tên: 1 cổng sinh được 29/30 seed, 3 cổng 26/30, 5 cổng 24/30, 8 cổng 9/30.
- **Hình:** cổng vào có miệng loe, lõi tối, mũi tên trắng chỉ vào; cổng ra có cột tròn, lõi sáng, mũi tên chỉ ra. Cổng chéo là cổng thẳng xoay 45°, nhỏ hơn một chút. Mỗi cặp một màu; đường nối nét đứt mờ, cong, có dấu `>` chỉ chiều. Số lượt nằm ở mặt sau; hết lượt thì cổng xám và đường nối mờ hẳn. Tia ngắm và hoạt ảnh trườn đi xuyên qua cổng.

## Hình ảnh và âm thanh

Nền trắng, điểm lưới `#CBD5E8`, mũi tên xanh `#1F6FEB` bo góc, bị chặn `#E5484D`, gợi ý `#F5A524`. Vệt cầu vồng khi thoát. HUD bo tròn. Hình tự vẽ bằng mesh/sprite đơn giản, âm thanh tổng hợp bằng code, nên không vướng bản quyền.

```
┌──────────────────────┐
│ ◀   ⏱ 1:27  ♥♥♥   ⏸ │
│        Level 3       │
│   ┌───▶  ·  ▲  ·     │
│   │  ·  ┌───┘  ·     │
│   └──┐  │  ◀───┐     │
│      ·  ·      │     │
│         💡 3         │
└──────────────────────┘
```

## Phương án đã cân nhắc

| Cách làm | Được | Mất |
|---|---|---|
| **Unity + Web trên itch.io (chọn)** | Repo đã là project Unity; người chấm bấm link là chơi | Phải cài Web Build Support (tải 1,09 GB, chiếm 5,87 GB); tải trang nặng hơn web thuần |
| Unity + APK | Cảm giác mobile thật | Tải 1,84 GB trở lên; người chấm phải cài file lạ, cần máy Android |
| TypeScript + Canvas | Nhẹ nhất, deploy dễ nhất | Bỏ project Unity đã tạo, không thể hiện kỹ năng Unity |

Cách diễn hoạt: cắt đoạn `[d, d + chiều dài]` trên đường gồm thân cộng tia thoát, rồi vẽ bằng LineRenderer. Không dùng physics vì luật là rời rạc, và tính bằng lưới thì chính xác và test được.

## Quyền của người làm

Tự quyết tốc độ, easing, kích thước nút và cách chia prefab, miễn đúng bảng luật và chơi được ở 360×640.
