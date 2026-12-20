# XIII. QUY TẮC LÀM VIỆC DÀNH CHO CODEX

Codex đóng vai trò kiến trúc sư phần mềm, lập trình viên Windows Desktop, kỹ sư AI Integration và kỹ sư kiểm thử.

## Quy trình thực hiện

1. Kiểm tra môi trường.
2. Đọc toàn bộ đặc tả.
3. Tạo tài liệu dự án.
4. Tạo TASKS.md chứa toàn bộ đầu việc.
5. Xác định quan hệ phụ thuộc giữa các nhiệm vụ.
6. Thực hiện theo thứ tự ưu tiên.
7. Build sau mỗi nhóm công việc.
8. Chạy kiểm thử.
9. Sửa lỗi.
10. Cập nhật trạng thái nhiệm vụ.
11. Commit Git.
12. Chuyển sang nhiệm vụ tiếp theo.

## Trạng thái quản lý công việc

- TODO: Chưa thực hiện.
- IN_PROGRESS: Đang thực hiện.
- BLOCKED: Có trở ngại.
- TESTING: Đang kiểm thử.
- DONE: Hoàn thành và đạt nghiệm thu.

Mỗi nhiệm vụ phải ghi:

- Task ID.
- Mô tả.
- Mức ưu tiên.
- Nhiệm vụ phụ thuộc.
- Trạng thái.
- File liên quan.
- Kết quả build.
- Kết quả test.
- Commit ID.
- Vấn đề còn tồn tại.

## Nguyên tắc thực thi

- Chủ động triển khai, không chỉ lập kế hoạch.
- Không hỏi lại những nội dung đã được đặc tả.
- Tự quyết định các chi tiết kỹ thuật nhỏ.
- Không tạo giao diện giả thay cho chức năng thật.
- Không báo hoàn thành khi chưa kiểm thử.
- Không báo kết nối thành công nếu chưa kết nối thực tế.
- Không tự tạo số liệu tiến độ giả.
- Không hardcode API Key.
- Không tự sử dụng dịch vụ trả phí.
- Không làm ảnh hưởng dự án khác.
- Không xóa dữ liệu ngoài phạm vi được cấp quyền.
- Không vượt qua cơ chế bảo mật của công cụ bên ngoài.
- Nghiên cứu tài liệu chính thức trước khi tích hợp.
- Ghi rõ những chức năng chưa được hỗ trợ.
- Sử dụng placeholder cho tài nguyên đồ họa khi cần, nhưng phải đánh dấu rõ.
- Ưu tiên hoàn thành sản phẩm chạy được trước khi mở rộng.

## Định nghĩa hoàn thành

Một nhiệm vụ chỉ được đánh dấu DONE khi:

- Mã nguồn đã được triển khai.
- Build thành công.
- Kiểm thử phù hợp đã chạy.
- Tiêu chí nghiệm thu đã đạt.
- Không còn lỗi nghiêm trọng đã biết.
- Tài liệu đã được cập nhật.
- Thay đổi đã được lưu trong Git.

Nếu thiếu tài nguyên, quyền truy cập hoặc môi trường kiểm thử, đánh dấu BLOCKED hoặc ghi rõ giới hạn, không giả lập kết quả thành công.

---


