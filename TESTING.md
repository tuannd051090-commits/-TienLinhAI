# Kiểm thử
Chạy dotnet test. Kiểm tra thủ công kéo thả, xuyên chuột, khay hệ thống, icon, đổi DPI, khóa máy, tắt màn hình, ngủ đông, che kín, toàn màn hình và khởi động lại. Đối chiếu bộ đếm trước và sau mỗi thao tác.

## Kiểm thử tự động
- dotnet test tests -c Release kiểm tra ngưỡng 15 cảnh giới, thời gian bị gián đoạn và đổi ngày, lưu lặp rồi mở lại SQLite, tạo snapshot và chống ghi đè.
- dist/Portable/TienLinhAI.exe --smoke dùng thư mục mới trong TEMP, mở hồ sơ, kiểm tra dừng đếm khi ẩn và đếm tiếp khi hiện, kích hoạt thăm icon và ngự kiếm, kiểm tra đọc lại SQLite. Xem smoke.txt hoặc events.jsonl trong thư mục TienLinh-* vừa tạo. Không chạy khi có ứng dụng toàn màn hình.
- scripts/offline.ps1 dựng PNG của 23 trạng thái trong dist/render-* bằng WPF Framework. Kiểm tra ảnh không đồng nghĩa với nghiệm thu mọi chuyển động.
