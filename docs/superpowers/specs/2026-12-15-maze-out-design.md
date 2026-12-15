# Thiết kế: game giải đố lấy ý tưởng từ Maze Out! – Tap Puzzle

Trạng thái: **đã duyệt** · 2026-12-15 · cập nhật cùng ngày theo mục 2 của đề bài

## Mục đích

Bài nộp vòng Builder của VNG Launchpad Apprentice. Người chấm mở một link, chơi hết 5 màn trong vài phút và thấy cơ chế mượt, dễ hiểu: nhìn ra thứ tự, chạm, mũi tên trườn đi. Game gốc chỉ là nguồn ý tưởng; màn chơi, độ khó và cơ chế thêm là của riêng game này.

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

**Làm:** cơ chế chính, đồng hồ, 3 tim, gợi ý 3 lượt mỗi lần chơi, thắng/thua/chơi lại/màn tiếp theo, tạm dừng, chọn màn, lưu màn đã mở, hiệu ứng và âm thanh, hướng dẫn ở màn 1, công cụ kiểm tra màn trong Editor (điểm cộng).

**Chờ người dùng quyết:** cách sinh màn, độ khó từng màn, cơ chế thêm.

**Không làm:** coin, shop, quảng cáo, năng lượng, sự kiện, nhân vật, tài khoản, 3 booster còn lại, zoom bàn chơi.

**Thất bại nếu:** link không mở được trên điện thoại, có màn không giải được, thêm màn phải sửa code, hoặc chạm đúng mà game nhận sai.

## Luật chi tiết

| Tình huống | Kết quả |
|---|---|
| Chạm mũi tên có đường thẳng phía trước trống tới mép | Thoát. Ô được giải phóng ngay, chạm mũi tên kế tiếp được liền |
| Chạm mũi tên bị chặn | Trườn tới sát vật cản, chớp đỏ, lùi về. Trừ 1 tim |
| Chạm mũi tên đang diễn hoạt | Bỏ qua |
| Chạm cách mọi mũi tên quá 0,6 ô | Bỏ qua, không trừ tim |
| Chạm giữa hai mũi tên, chênh khoảng cách dưới 0,1 ô | Bỏ qua, không trừ tim (cải tiến so với game gốc) |
| Mũi tên cuối thoát | Thắng ngay khi chạm, đồng hồ dừng |
| Tim về 0 hoặc giờ về 0 | Thua, hiện lý do và nút chơi lại |
| Bấm gợi ý | Nhấp nháy một mũi tên thoát được, trừ 1 lượt |
| Tạm dừng, đổi tab, mất focus | Đồng hồ dừng, không nhận chạm |

Đồng hồ chạy ngay khi bàn hiện ra. Thắng màn N mở màn N+1; thắng màn cuối hiện màn hình hoàn thành.

## Màn chơi

**Nội dung 5 màn: chưa quyết.** Người dùng sẽ báo cách sinh màn, độ khó và cơ chế thêm. Ràng buộc từ đề bài: khó dần, màn 1 hiểu ngay, màn 5 phải suy nghĩ thật sự.

**Cách lưu:** mỗi màn là một file text trong `Resources/Levels/`, đặt tên `level_NN.txt`. Game tự đọc mọi file theo thứ tự tên, nên thêm màn 6 chỉ là thêm `level_06.txt`. Lưới chọn màn, nút Next và màn hình hoàn thành đều lấy số màn từ đây.

**Công cụ kiểm tra màn (điểm cộng):** menu `MazeOut > Check Levels` trong Editor liệt kê từng màn với:

| Cột | Ý nghĩa |
|---|---|
| Solvable | Giải được hay không; nếu không, những mũi tên nào bị kẹt |
| Min taps | Số lần chạm tối thiểu. Với luật hiện tại luôn bằng số mũi tên, vì mỗi mũi tên phải chạm đúng một lần |
| Free at start | Số mũi tên thoát được ngay từ đầu; càng ít càng khó tìm nước đi đầu |
| Layers | Số lượt nếu mỗi lượt gỡ hết mũi tên đang thoát được; càng nhiều thì chuỗi phụ thuộc càng dài |

Hai cột cuối là thước đo độ khó. Test tự động cũng chạy bộ giải này trên mọi file màn.

## Hình ảnh và âm thanh

Nền xanh nhạt `#EEF4FF`, điểm lưới `#CBD5E8`, mũi tên xanh `#1F6FEB` bo góc, bị chặn `#E5484D`, gợi ý `#F5A524`. Vệt cầu vồng khi thoát. HUD bo tròn. Hình tự vẽ bằng mesh/sprite đơn giản, âm thanh tổng hợp bằng code, nên không vướng bản quyền.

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
