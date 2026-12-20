# Kiểm thử
Chạy dotnet test. Kiểm tra thủ công kéo thả, xuyên chuột, khay hệ thống, icon, đổi DPI, khóa máy, tắt màn hình, ngủ đông, che kín, toàn màn hình và khởi động lại. Đối chiếu bộ đếm trước và sau mỗi thao tác.

## Kiểm thử tự động
- dotnet test tests -c Release kiểm tra ngưỡng 15 cảnh giới, thời gian bị gián đoạn và đổi ngày, lưu lặp rồi mở lại SQLite, tạo snapshot và chống ghi đè.
- dist/Portable/TienLinhAI.exe --smoke dùng thư mục mới trong TEMP, mở hồ sơ, kiểm tra dừng đếm khi ẩn và đếm tiếp khi hiện, kích hoạt thăm icon và ngự kiếm, kiểm tra đọc lại SQLite. Xem smoke.txt hoặc events.jsonl trong thư mục TienLinh-* vừa tạo. Không chạy khi có ứng dụng toàn màn hình.
- scripts/offline.ps1 dựng PNG của 23 trạng thái trong dist/render-* bằng WPF Framework. Kiểm tra ảnh không đồng nghĩa với nghiệm thu mọi chuyển động.

## Kết quả Windows 10 build 19045
Release .NET SDK 10.0.405 đạt, 0 cảnh báo, 0 lỗi. xUnit đạt 4/4. Bản tự chứa thoát mã 0 ở chế độ --smoke sau khi sửa binding. Cửa sổ 171 × 200, đọc 58 icon, tổng 4906 ms khi ghi biên bản. Chưa kiểm tra thực địa Windows 11, đa DPI, khóa và nguồn điện, che khuất phức tạp, phiên nhiều giờ hoặc nâng cấp.
