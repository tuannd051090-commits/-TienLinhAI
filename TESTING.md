# Kiểm thử
Chạy dotnet test. Kiểm tra thủ công kéo thả, xuyên chuột, khay hệ thống, icon, đổi DPI, khóa máy, tắt màn hình, ngủ đông, che kín, toàn màn hình và khởi động lại. Đối chiếu bộ đếm trước và sau mỗi thao tác.

## Kiểm thử tự động
- dotnet test tests -c Release kiểm tra ngưỡng 15 cảnh giới, thời gian bị gián đoạn và đổi ngày, lưu lặp rồi mở lại SQLite, tạo snapshot và chống ghi đè.
- dist/Portable/TienLinhAI.exe --smoke dùng thư mục mới trong TEMP, mở hồ sơ, kiểm tra dừng đếm khi ẩn và đếm tiếp khi hiện, kích hoạt thăm icon và ngự kiếm, kiểm tra đọc lại SQLite. Xem smoke.txt hoặc events.jsonl trong thư mục TienLinh-* vừa tạo. Không chạy khi có ứng dụng toàn màn hình.
- scripts/offline.ps1 dựng PNG của 23 trạng thái trong dist/render-* bằng WPF Framework. Kiểm tra ảnh không đồng nghĩa với nghiệm thu mọi chuyển động.

## Kết quả Windows 10 build 19045
Release .NET SDK 10.0.405 đạt, 0 cảnh báo, 0 lỗi. xUnit đạt 4/4. Bản tự chứa thoát mã 0 ở chế độ --smoke sau khi sửa binding. Cửa sổ 171 × 200, đọc 58 icon, tổng 4906 ms khi ghi biên bản. Chưa kiểm tra thực địa Windows 11, đa DPI, khóa và nguồn điện, che khuất phức tạp, phiên nhiều giờ hoặc nâng cấp.

## ThanhY-02 • Windows 10 x64
Release 0 lỗi, 0 cảnh báo. 9/9 xUnit đạt, gồm 5 kiểm tra mới cho mép cửa sổ, tọa độ âm và quỹ đạo. Bản Framework dựng 23 PNG sau khi chạy 76 khung mỗi tư thế. Một số tư thế dùng chung chuyển động.
Bản tự chứa --smoke thoát 0. Đã đọc 58 icon, đậu thành công, bám theo cửa sổ WPF thử dịch 64 × 38 pixel, đi dọc mép và nhả khi cửa sổ đóng. Đã kiểm tra ẩn/hiện. Kiểm tra đột phá đưa bản ghi tạm tới 450 ms trước mốc 8 giờ rồi để đồng hồ chạy tiếp, xác minh lịch sử và trang bị trong SQLite. Không phải phép đo liên tục 8 giờ.
Chưa kiểm thử dài hạn, thay đổi DPI giữa nhiều màn hình, di chuyển icon thật, khóa Windows, tắt màn hình hoặc ngủ đông trên máy thực.

## ThanhY-Assets
Build Release .NET 10 đạt 0 lỗi, 0 cảnh báo. xUnit 19/19 đạt. Test-Json xác thực ba mẫu starter, example, full. Mẫu full mô tả 95 frame, chưa có ảnh sản xuất.

Chạy TienLinhAI.exe --preview --smoke để tạo PNG kỹ thuật ở TEMP, nạp hai JSON mẫu starter và example, đổi trạng thái Walk và Happy, thử JSON lỗi, gỡ manifest và xác nhận dự phòng. Cần các tệp mẫu trong thư mục tài nguyên. Kết quả thực tế mã 0. Chạy --smoke cho Desktop Pet cũng đạt mã 0, 59 icon, đậu icon, bám cửa sổ, ẩn hiện, đột phá giả lập và SQLite. Chưa đo RAM khi nạp 23 sheet thật.

## HD V3.1
Release không lỗi, không cảnh báo, 27/27 xUnit đạt. EXE --smoke thoát 0 với 64 icon, theo cửa sổ, kiểm tra chuyển trạng thái khi có hoạt động giả lập, lưu đột phá khi đang kéo và phát sau khi thả. --preview --smoke thoát 0 với bộ PNG tạm, thay nóng, JSON sai và dự phòng. Đã đối chiếu SHA-256 của tài nguyên gốc và các tệp bản phát hành. Xem docs/HD-V3.1-PERF.md.
