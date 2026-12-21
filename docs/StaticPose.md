# Hai tư thế tĩnh của Tiểu Thanh Y

Gói ThanhY-StaticPose-Patch.zip được ghép vào bản c898bf4. Có thể khôi phục từ dist/Before-StaticPose-c898bf4.zip hoặc chạy lại thư mục bản phát hành cũ. Hai sheet nhiều khung vẫn còn nguyên.

Mỗi tư thế dùng một PNG 720 × 840, khung 0, điểm neo (360, 736), một cột, 1 FPS và lặp. Vòng sprite không quyết định lúc kết thúc hành vi. Bộ điều khiển vẫn có thể chuyển tư thế khi có sự kiện hoặc hết thời gian hành vi. Bộ dựng hiệu ứng dùng thời gian đơn điệu riêng. Hai tư thế tính kỳ cập nhật kế tiếp từ lúc vào trạng thái để tránh dồn độ trễ của bộ hẹn giờ. Mỗi lớp có 65 mốc trong vòng 16 giây. Góc cuối của vòng sáng là 360°, tương đương 0°. Các giá trị đầu và cuối còn lại khớp nhau.

Đã đối chiếu cả hai JSON với bản sao lưu, giữ nguyên 21 cặp cấu hình khác. Năm texture trùng từng byte nên giữ bản sẵn có. Dự án tại thời điểm tích hợp dùng VFX V1 và không có FlightRibbon V2. Không sửa Fly, logic tu luyện hoặc dữ liệu người dùng.

Kiểm tra cửa sổ WPF thật dùng SQLite trong bộ nhớ. Chuyển Fly sang từng tư thế và quan sát 32,6 giây mỗi tư thế ở mức Trung bình. Theo dõi chỉ số khung, tọa độ trên màn hình và số lần ghi nhận biên vùng vẽ lớp sau thay đổi. Số lần thay đổi này không đo trực tiếp tần số quét màn hình.

Bản c76d1e9 build Release x64 không có cảnh báo hoặc lỗi, 30/30 kiểm thử đạt. Hai chế độ smoke EXE và Preview đạt. Đả tọa có 1.617 mẫu và 942 thay đổi VFX. Ngủ có 1.736 mẫu và 951 thay đổi VFX. Cả hai giữ nguyên khung 0 và tọa độ (980, 440). Đã thử hai hướng trên hai trạng thái, nền sáng và tối trong Preview, tắt hiệu ứng, chất lượng thấp, tạm dừng di chuyển, ẩn rồi hiện lại. Chưa thử chuyển ứng dụng toàn màn hình thực tế trong hai tư thế.
