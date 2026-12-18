# Nhật ký dùng AI

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |
|---|---|---|---|
| Khởi tạo dự án | Claude Code | Viết CLAUDE.md, bản thiết kế và kế hoạch; dựng project Unity | Sửa file CLAUDE.md |
| Mũi tên, màn hình thử | Claude Code | Viết luật kiểm tra đường ra, prefab Arrow, hiệu ứng thoát và chớp đỏ; bố trí bàn 10 mũi tên, bộ đếm, nút Restart, kèm test | Không |
| Hiệu ứng chọn đúng, chọn sai, tia ngắm | Claude Code | Thêm lấy đà, đổi màu, tia sáng khi đúng; va đập, lắc, rung màn hình khi sai; ấn giữ thì hiện tia ngắm, thả tay mới đi, kèm test | Không |
| Lưới chấm, các nút, lưu tiến trình | Claude Code | Vẽ chấm mờ ở mỗi điểm lưới; bỏ dòng đếm mũi tên, thay chữ Restart bằng biểu tượng xoay vòng; nút sang màn kế, ẩn ở màn cuối; hai nút chỉ hiện khi xong màn; nhớ màn đang chơi, kèm test | AI định lưu cả các mũi tên đã gỡ, yêu cầu bỏ, chỉ lưu tới màn |
| Mũi tên đi chéo, cổng dịch chuyển | Claude Code | Thêm 4 hướng chéo và luật chặn khi hai đường chéo cắt nhau; cổng một chiều có số lượt: vẽ mẫu, luật, bộ giải, công cụ sinh đặt cổng, hình và đường nối trong game, tia ngắm xuyên cổng, kèm test | Duyệt mẫu cổng: yêu cầu cổng chéo cùng cỡ, nền xoay theo hướng, chặn như cổng thẳng; tia ngắm phải đi qua cổng |
| Công cụ sinh màn, kiểm tra màn | Claude Code | Chuyển màn sang JSON, viết bộ giải, đo độ khó bằng mô phỏng, cửa sổ sinh màn, 5 màn nháp; công cụ kiểm tra cả thư mục màn: giải được, số chạm tối thiểu, lời giải, vòng kẹt, so với thử vét cạn, kèm test | Không |
| Bàn lớn hơn | Claude Code | Nới bàn tới 30×40, sửa cách sinh để bàn lớn vẫn giải được, 5 màn nháp to dần, kèm test | Không |
| Lấp kín bàn | Claude Code | Thêm bước lấp mọi ô trống mà vẫn giải được, chỉnh lại công thức độ khó, sinh lại 5 màn | Phát hiện bàn sinh ra còn ô trống, khác game gốc, và yêu cầu sửa |
| Bàn có hình, vẽ tay | Claude Code | Thêm phần tô hình bàn, đọc hình từ ảnh, vẽ sẵn mũi tên; công cụ lấp phần còn lại và kiểm tra giải được, kèm test | Không |
| Thang độ khó | Claude Code | Thêm bước tinh chỉnh bàn: Difficulty 100 thì mỗi lúc chỉ một mũi tên thoát được; sinh lại 5 màn, kèm test | Chơi thử thấy mức 100 vẫn dễ, yêu cầu định nghĩa lại mức khó nhất |
| Chuỗi combo, âm thanh, pháo hoa | Claude Code | Đếm số mũi tên gỡ đúng liên tiếp dưới 2 giây, hiện số và thanh thời gian, hiệu ứng to dần; tự tổng hợp tiếng cao dần theo chuỗi và tiếng khi bị chặn; pháo hoa, nhạc thắng và chữ nhiều màu khi xong màn, kèm test | Chơi thử thấy chữ chuỗi và chữ thắng bị mất nét do font, âm thanh khó nghe; yêu cầu sửa cả hai |
| Màn hình bắt đầu | Claude | Viết màn hình bắt đầu: tên game, nút Play, nút chọn màn khoá màn chưa tới, nhớ màn xa nhất; menu dựng màn hình vào scene, kèm test | Chưa biên dịch và chạy thử trong Unity lúc viết |
| Tim và đồng hồ | Claude | Thêm 3 tim (mỗi lần mũi tên bị chặn mất 1 tim) và đồng hồ đếm ngược theo thời gian của màn; hết tim hoặc hết giờ thì thua, hiện chữ và nút chơi lại; đồng hồ góc trên trái, tim góc trên phải, menu dựng vào scene, kèm test | Chưa biên dịch và chạy thử trong Unity lúc viết |
