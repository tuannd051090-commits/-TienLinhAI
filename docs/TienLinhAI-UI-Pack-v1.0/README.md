# Tiên Linh AI — Bộ thiết kế UI làm việc v1.0

Bộ tài liệu giao cho Antigravity để triển khai sáu bảng làm việc của Tiểu Thanh Y. Đây là mockup, quy chuẩn thiết kế và yêu cầu triển khai; chưa phải mã tích hợp hoặc bộ cài.

## Cách dùng
1. Giải nén ZIP vào thư mục tài liệu riêng trong dự án Tiên Linh AI, ví dụ `docs/ui-pack-v1`. Không ghi đè mã nguồn hay ảnh đang dùng.
2. Mở đúng workspace mã nguồn hiện tại của Tiên Linh AI bằng Antigravity.
3. Mở file `PROMPT_ANTIGRAVITY.md`, sao chép toàn bộ nội dung vào hội thoại lập trình. Nếu giải nén ở nơi khác, chỉ rõ đường dẫn tương ứng.
4. Yêu cầu Antigravity đọc các hình tham chiếu và quy chuẩn rồi thực hiện trên dự án hiện có. Chạy và kiểm thử bản build trên Windows, đối chiếu từng bảng với ảnh mẫu trước khi hợp nhất.
5. Dùng `02-quy-chuan/03-kiem-thu.md` để kiểm tra kết quả.

## Nội dung
- `01-tham-chieu/01-Lich-CongViec-TapTrung.png`: Linh Lịch, Việc hôm nay, Đả tọa tập trung.
- `01-tham-chieu/02-BaoThuc-GhiChu-NhatKy.png`: Linh Chung, Ghi chú, Nhật ký tu luyện.
- `02-quy-chuan/01-design-system.md`: bố cục, màu, typography, trạng thái và hành vi.
- `02-quy-chuan/02-design-tokens.json`: thông số thiết kế có cấu trúc, có thể chuyển thành resource WPF hoặc theme tương ứng.
- `02-quy-chuan/03-kiem-thu.md`: tiêu chí nghiệm thu.
- `PROMPT_ANTIGRAVITY.md`: prompt chính.

**Lưu ý:** Các số liệu, ngày tháng và nhiệm vụ trong ảnh chỉ là dữ liệu minh họa. Không hardcode chúng. Ảnh toàn bảng chỉ để đối chiếu thị giác, không dùng làm nền UI hay ảnh nút bấm. Tái tạo bằng control thật và dùng asset Thanh Y đã được duyệt trong dự án.
