# Thiết kế: tái hiện Maze Out! – Tap Puzzle

Trạng thái: **đã duyệt** · 2026-12-15

## Mục đích

Bài nộp vòng Builder của VNG Launchpad Apprentice. Người chấm mở một link, chơi hết 5 màn trong vài phút và thấy đúng cảm giác của game gốc: nhìn ra thứ tự, chạm, mũi tên trườn đi.

Đề bài yêu cầu: bản chơi được (link web hoặc APK), repo công khai, nhật ký AI 5–15 dòng, README một trang trả lời 4 câu, video 1 phút (không bắt buộc).

**Còn thiếu từ đề bài:** mục 1, mục 2, nội dung 4 câu của README và hạn nộp không có trong ảnh. Con số 5 màn suy ra từ dòng "Quay màn hình bạn chơi qua 5 màn".

## Game gốc hoạt động thế nào

Thấy trực tiếp trong [trang App Store](https://apps.apple.com/us/app/maze-out-tap-puzzle/id6762192889) và [video màn 1–20](https://www.youtube.com/watch?v=e45Uv_THi6A):

- Mũi tên là đường gấp khúc trên lưới điểm. Khi thoát, thân trườn theo đầu và để lại vệt cầu vồng.
- HUD có đồng hồ đếm ngược (3:00 ở các màn đầu), 3 tim, nút quay lại, nút tạm dừng, 4 booster mỗi loại 3 lượt.
- Màn sau có vật cản, ví dụ khối đếm số; mô tả cửa hàng còn nêu mũi tên nối nhau, góc và ống.

Người chơi kể trong đánh giá: chạm nhầm thì mất tim, và game hay nhận nhầm mũi tên ở cạnh.

Suy đoán, chưa thấy tận mắt: mũi tên bị chặn sẽ nảy lại; booster bóng đèn là gợi ý.

## Phạm vi

**Làm:** 5 màn khó dần, đồng hồ, 3 tim, gợi ý 3 lượt mỗi lần chơi, thắng/thua/chơi lại/màn tiếp theo, tạm dừng, chọn màn, lưu màn đã mở, hiệu ứng và âm thanh, hướng dẫn ở màn 1.

**Làm thêm nếu còn thời gian:** khối đếm số, công cụ sinh màn trong Editor.

**Không làm:** coin, shop, quảng cáo, năng lượng, sự kiện, nhân vật, tài khoản, 3 booster còn lại, zoom bàn chơi.

**Thất bại nếu:** link không mở được trên điện thoại, có màn không giải được, hoặc chạm đúng mà game nhận sai.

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

Đồng hồ chạy ngay khi bàn hiện ra. Thắng màn N mở màn N+1; thắng màn 5 hiện màn hình hoàn thành.

## Năm màn

Đã sinh và kiểm tra trước, nằm ở `docs/levels/`. "Lớp" là số lượt gỡ tối thiểu nếu mỗi lượt gỡ hết những mũi tên đang thoát được; càng nhiều lớp, càng ít mũi tên mở sẵn thì càng khó.

| Màn | Lưới | Mũi tên | Thoát được lúc đầu | Lớp | Giờ |
|---|---|---|---|---|---|
| 1 | 5×6 | 8 | 3 | 4 | 90s |
| 2 | 7×8 | 11 | 3 | 5 | 120s |
| 3 | 9×10 | 17 | 3 | 7 | 150s |
| 4 | 10×12 | 23 | 1 | 8 | 180s |
| 5 | 12×14 | 27 | 1 | 10 | 180s |

Cách sinh: đặt mũi tên theo thứ tự ngược với thứ tự gỡ. Mỗi mũi tên mới chỉ được đặt khi đường ra của nó đang trống, nên màn luôn giải được. Thử 2.000 bàn, không bàn nào bị kẹt. Số giờ là ước lượng, cần chỉnh sau khi người thật chơi.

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
