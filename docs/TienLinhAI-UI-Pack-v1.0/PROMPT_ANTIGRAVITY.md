# Yêu cầu triển khai: Tiên Linh AI – Bộ bảng làm việc Tiểu Thanh Y

Bạn là lập trình viên chính của dự án Tiên Linh AI hiện tại. Hãy đọc mã nguồn, phân tích kiến trúc, sau đó triển khai, build và kiểm thử trực tiếp bộ UI làm việc theo 2 ảnh tham chiếu trong gói này. Mục tiêu là ứng dụng Windows hoạt động thực tế, không chỉ tạo ảnh demo hay web mockup.

## 1. Khảo sát và bảo toàn dự án
- Xác định đúng solution/project, framework/target runtime, điểm khởi động, các cửa sổ hiện có, theme/resources, luồng trạng thái nhân vật, tính năng lịch/nhắc việc/focus, lưu dữ liệu, tích hợp AI/MCP nếu có. Nếu đang dùng WPF/.NET, dùng XAML, ResourceDictionary, styles/templates, binding/command theo kiến trúc hiện hữu. Nếu thực tế dùng framework khác thì áp dụng tương đương; không đổi stack chỉ vì gói thiết kế.
- Kiểm tra trạng thái Git và build gốc. Tách thay đổi thành nhánh hoặc commit riêng nếu có thể, bảo toàn thay đổi chưa commit của chủ dự án. Ghi lại lỗi baseline nếu có.
- Không tạo app mới thay thế Tiên Linh AI, không xóa chức năng hiện có, không đổi nhân vật, sprite, nền Đào Viên, bộ hoạt ảnh, VFX, combo, dữ liệu người dùng hoặc tích hợp AI/MCP đã có. Không cài thêm wallpaper engine, yêu cầu API trả phí, thêm telemetry hoặc sửa dependency không cần thiết.
- Không tự push, phát hành Microsoft Store, xóa dữ liệu, thay đổi tài khoản hay bản cài đang chạy. Dùng dữ liệu giả lập và profile thử cho kiểm thử.
- Đọc cả 2 PNG và toàn bộ tài liệu trong `02-quy-chuan`. Đọc ảnh thật để đối chiếu, không chỉ đọc tên file. Nếu ảnh không thể mở, báo rõ và dùng phần mô tả, không tự bịa bản tham chiếu.
- Hãy chọn thay đổi nhỏ, có thể hoàn tác. Tự xử lý các lỗi thông thường và kiểm thử qua đúng điểm vào ứng dụng người dùng. Chỉ hỏi khi gặp quyết định vượt phạm vi hoặc rủi ro dữ liệu.

## 2. Thiết kế chung (bắt buộc)
Xây dựng một theme dùng chung cho cả sáu panel:
- Kính tím đậm trong mờ (có nền đặc thay thế nếu OS/thiết lập không hỗ trợ), chữ trắng ngà, viền vàng ấm rất mảnh, góc bo, ánh sáng dịu; hoa sen ở tiêu đề, họa tiết mây/hoa đào tại góc. Không neon gắt. Bố cục rõ ràng, dễ đọc ngay trên nền sáng.
- Tiêu đề trái, nút thu nhỏ/đóng phải; cửa sổ kéo được, giữ trong vùng màn hình làm việc. Không ép always-on-top; dùng tùy chọn hiện có hoặc bổ sung tùy chọn riêng. Chỉ mở panel cần thiết, không tự bung tất cả sáu bảng khi mở máy.
- Dùng chung button, icon, input, checkbox, toggle, tab, card, progress, divider, tooltip, empty/error/disabled state. Mỗi bảng là view riêng dùng control thật. Nền/viền/ornament tách khỏi nội dung; không nhúng screenshot làm UI.
- Ưu tiên font Segoe UI hoặc font hiện có hỗ trợ tiếng Việt; icon nét vàng, kích thước đồng nhất. Phông chữ/ảnh nhân vật dùng asset được duyệt trong app, không đổi kiểu tóc/khuôn mặt.
- Theo design tokens, độ trong suốt và kích thước là giá trị đề xuất, có thể điều chỉnh nhỏ khi thấy ảnh native. Không hy sinh độ đọc, khả năng thao tác bằng chuột/bàn phím để giữ pixel ảnh bằng mọi giá.
- Thanh Y nói ngắn gọn, có nút tắt thoại; trong phiên tập trung không làm gián đoạn bằng thoại/VFX tự phát. Bọt thoại tự biến mất. Không tạo nhân vật thứ hai trùng lặp với mascot hiện có.

## 3. Sáu bảng cần triển khai
### 1. Linh Lịch
- Thanh chọn tuần (7 ngày, nút tuần trước/sau), ngày đang chọn nổi bật, tiêu đề ngày lấy từ lịch thật. Danh sách lịch sắp xếp theo giờ; chọn mục mở chỉnh sửa/xóa có xác nhận, nút + Thêm lịch.
- Form nhập tiêu đề, ngày/giờ bắt đầu, giờ nhắc tùy chọn, lưu/hủy; kiểm tra hợp lệ. Empty state rõ. Chuyển ngày hiển thị đúng dữ liệu.

### 2. Việc hôm nay
- Tiến độ hoàn thành X/Y và thanh tiến độ, danh sách checkbox; ưu tiên/đến hạn nếu mô hình hiện tại có.
- + Thêm việc, sửa, hoàn thành/bỏ hoàn thành; kiểm tra tiến độ thay đổi thật và dữ liệu tồn tại sau khởi động lại. Tách thao tác xóa khỏi checkbox; xác nhận xóa.
- Phần thưởng chỉ cấp theo quy tắc hiện có, không lặp khi tick/un-tick nhiều lần.

### 3. Đả tọa tập trung
- Tab Tập trung / Nghỉ ngơi, vòng tròn đồng hồ rõ ràng, ảnh chibi đả tọa nhỏ ở phía dưới không che thời gian.
- Mặc định 25 phút tập trung, 5 phút nghỉ; cho đổi thời lượng hợp lệ. Bắt đầu, tạm dừng, tiếp tục, dừng/hủy; trạng thái rõ ràng. Thu nhỏ không làm reset. Tính thời gian thực, không cộng dồn sai sau sleep/lock.
- Tích hợp qua state/event hiện có để Thanh Y đả tọa, hoàn thành phiên thì chỉ kích hoạt phần thưởng/hiệu ứng một lần. Nếu chưa có API đả tọa hoặc thưởng, dùng adapter an toàn, ghi rõ phần chưa tích hợp, không giả tăng cấp.
- Không theo dõi nội dung màn hình, dữ liệu gõ phím hoặc tài liệu để suy đoán người dùng học/làm việc. Phiên do người dùng chủ động bắt đầu.

### 4. Linh Chung (báo thức)
- Danh sách giờ/tên/lặp, switch bật tắt thật, thêm/sửa/xóa báo thức. Hằng ngày/ ngày trong tuần, snooze 5 phút hoặc tắt.
- Tôn trọng tùy chọn âm thanh/không làm phiền. Không tuyên bố báo thức chạy khi PC tắt/ngủ nếu chưa hỗ trợ; chỉ hiển thị trạng thái thực. Nhắc bỏ lỡ tối đa một lần hoặc cho kiểm tra lịch sử, không phát hàng loạt khi mở lại.

### 5. Ghi chú
- Danh sách ghi chú và vùng nhập nội dung, tiêu đề, ghim/bỏ ghim; lưu, đổi ghi chú, xử lý thay đổi chưa lưu hoặc autosave có kiểm chứng.
- Sử dụng văn bản thuần, không thực thi HTML/mã nhập từ người dùng. Lưu cục bộ, không gửi nội dung sang AI/cloud mặc định.

### 6. Nhật ký tu luyện
- Số phút tập trung thực, số nhiệm vụ hoàn thành, linh lực nhận hợp lệ, biểu đồ 7 ngày đơn giản, nút Xem lịch sử/chọn ngày.
- Lấy dữ liệu từ focus/tasks/rewards services hiện hữu hoặc bổ sung lưu vết rõ ràng nếu chưa có. Không ghi sẵn số 90 hoặc dữ liệu mẫu vào profile thật. Chấp nhận dashboard trống/0 khi chưa có hoạt động.
- Mỗi phiên hoàn thành có định danh để chống thưởng/trùng lịch sử. Không tự đặt công thức tăng linh lực khác với hệ thống đang có.

## 4. Cách tổ chức kỹ thuật
- Tái sử dụng theme và view-model/services hiện có. Nếu chưa có thì tạo module rõ ràng, giao diện abstraction phù hợp, tránh thêm sáu bộ code xử lý trùng nhau. Đặt các resource có prefix riêng để không xung đột theme cũ.
- Lưu dữ liệu local theo cơ chế sẵn có (gồm migration có backup/khả năng quay lại nếu cần). Không ghi vào thư mục cài đặt chỉ đọc; dùng vùng dữ liệu người dùng theo app hiện hành. Dùng ID ổn định, thao tác lưu nguyên tử/transaction nếu phù hợp, giữ dữ liệu cũ.
- Không tự thêm tài khoản, server, đăng nhập, sync, AI API. Tính năng cơ bản chạy offline.
- Tránh render vòng lặp tốn CPU khi panel thu nhỏ/ẩn, giới hạn animation trang trí. Nếu không có hiệu ứng blur hệ thống tương thích Windows 10/11, dùng nền đặc tím có tương phản tốt thay cho hack không ổn định.
- Hỗ trợ DPI 100/125/150/200%, màn hình nhiều kích thước; text wrapping/truncation có tooltip; nếu thiếu chiều cao, scroll nội dung và giữ nút hành động dễ thấy. Điều hướng bàn phím, focus visible, tên accessibility đủ rõ.

## 5. Quy trình thực hiện
1. Khảo sát baseline, xác định file cần thay đổi và chụp UI hiện tại nếu chạy được.
2. Tạo theme/shared controls, triển khai Linh Lịch đầu tiên và so với ảnh.
3. Áp dụng sang 5 bảng còn lại, kết nối chức năng thật theo từng module. Kiểm tra bằng dữ liệu giả lập; đừng dừng ở layout.
4. Build dự án theo đúng lệnh/runtime hiện có; chạy bản Windows, mở từng bảng từ menu hoặc điểm vào hiện hữu, kiểm tra tất cả mục trong `03-kiem-thu.md`.
5. Sửa lỗi phát hiện, build lại và kiểm thử hồi quy. Chụp màn hình từng bảng ở trạng thái bình thường. Không chỉnh robot screenshot để che lỗi giao diện.
6. Trả kết quả: danh sách file đã thay, đã thực hiện/chưa thực hiện từng tính năng, lệnh build + kết quả, đường dẫn bản test nếu có, screenshot 6 bảng, checklist PASS/FAIL/NOT RUN có lý do. Chỉ nói hoàn thành khi đã kiểm tra; nếu môi trường không chạy được Windows, ghi rõ chưa test native và không khẳng định đã chạy.

**Định nghĩa hoàn thành**: 6 bảng mở và thao tác thực bằng chuột/bàn phím; UI thống nhất như ảnh mẫu; dữ liệu lưu được; không làm hỏng Thanh Y và các tính năng hiện có; có bằng chứng build/test. Chỉ thay đổi trong phạm vi dự án được người dùng giao.
