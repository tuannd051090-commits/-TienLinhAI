# Checklist nghiệm thu Windows

Đánh dấu PASS, FAIL hoặc NOT RUN, đính kèm bằng chứng/lý do. Không dùng dữ liệu thật để thử xóa hoặc migration.

## A. Trước khi sửa
- [ ] Xác định đúng workspace/solution/framework và build baseline.
- [ ] Bảo toàn file thay đổi chưa commit, dữ liệu và asset hiện tại.
- [ ] Chạy bản thử bằng profile riêng hoặc fixture cô lập; không ghi dữ liệu mẫu vào profile thật.

## B. Giao diện và tương tác
- [ ] Mở đủ 6 bảng từ đúng điểm vào ứng dụng; tên tiếng Việt đúng dấu.
- [ ] So ảnh thật với 2 mockup: khung, typography, navy/lavender, viền vàng, lotus, card, CTA đồng nhất; nội dung không bị họa tiết che.
- [ ] 1920×1080 100% và 150% DPI; độ phân giải nhỏ 1366×768; 200% hoặc nhiều màn hình nếu có. Không cắt nút, cuộn khi cần; panel không nằm ngoài màn hình.
- [ ] Nền sáng/tối, fallback không blur vẫn đọc tốt. Nút hover, pressed, disabled, focus rõ; Tab/Shift+Tab/Enter/Esc phù hợp; screen reader/names nếu có.
- [ ] Thu nhỏ, đóng, mở lại, kéo cửa sổ; không chặn click sang ứng dụng khác ở vùng ngoài panel; không tự chiếm focus.
- [ ] Giảm hiệu ứng/không làm phiền có tác dụng, không tăng nhiều CPU/GPU khi ẩn.

## C. Chức năng
- [ ] Lịch: đổi ngày/tuần, thêm/sửa/hủy lịch, lưu và nhắc hợp lệ; khởi động lại vẫn đúng.
- [ ] Việc: thêm, tick/untick, sửa, xóa có xác nhận; tiến độ đúng (0 mục không chia 0), không thưởng lặp.
- [ ] Tập trung: đổi phút, start/pause/resume/stop, kiểm thử 1 phút bằng fixture, thu nhỏ, sleep/lock, không trôi timer hoặc thưởng hai lần; Thanh Y không làm phiền lúc focus.
- [ ] Báo thức: một lần, lặp ngày, switch, snooze, tắt, bỏ lỡ khi máy ngủ; không phát hàng loạt sau resume; quyền âm thanh được tôn trọng.
- [ ] Ghi chú: tạo/đổi/sửa/ghim, lưu và khởi động lại; không mất văn bản, không gửi ra ngoài.
- [ ] Nhật ký: dữ liệu trống, dữ liệu thật fixture, đúng 7 ngày, số phút/nhiệm vụ/linh lực không đếm hai lần; lịch sử đúng.
- [ ] Lưu lại dữ liệu người dùng với vị trí phù hợp, kiểm thử migration trong bản sao nếu đổi schema.

## D. Hồi quy
- [ ] Thanh Y giữ nguyên nhân vật, animation, vị trí/drag, wallpaper, VFX, combo; tính năng AI/MCP hiện có không bị phá.
- [ ] Không thêm mạng/API trả phí mặc định; các bảng cơ bản hoạt động offline.
- [ ] Build sạch bằng lệnh dự án; không có lỗi runtime ở luồng mở 6 bảng.
- [ ] Chụp 6 ảnh native rõ ràng, lưu kết quả build/test và danh sách diff; ghi rõ mục chưa kiểm thử hoặc không có môi trường.
