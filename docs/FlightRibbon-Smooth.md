# FlightRibbon • Cải thiện nhịp cập nhật

Bản nền 023e338. Mã và tài nguyên trước thay đổi ở dist/Before-Smooth-023e338.zip. Mở TienLinhAI.exe trong dist/ThanhY-FlightRibbon-Smooth sau khi thoát phiên cũ. Giữ thư mục assets cạnh ứng dụng. Quay lại bằng EXE trong dist/ThanhY-FlightRibbon nếu cần.

## Lỗi CheckEffects

Nhật ký cũ ghi InvalidOperationException trước khi có ảnh Preview, không có thông báo chi tiết. Đã tái hiện một nguyên nhân bằng cách giữ gói sprite ở trạng thái chưa sẵn sàng trong 2.050 ms. Trước khi sửa, CheckEffects chạy Magic ngay khi texture đã có. Effects lại cần cả sprite và texture. Sau 1.600 ms, kiểm tra báo Overlay order khi chưa có lớp để kiểm tra. Không đủ dữ liệu để kết luận mọi lần lỗi cũ đều do tải chậm.

Bản mới chờ cả hai bộ tài nguyên tối đa 15 giây rồi chờ tối đa 3,5 giây để khung Magic có cả hai mặt vẽ đủ lớn và hai cửa sổ có kích thước thật. Vẫn kiểm tra thứ tự hai cửa sổ và WindowFromPoint. Chờ tín hiệu xem trước riêng trước khi đo thời gian. Thêm chi tiết vào nhật ký nếu CheckEffects lỗi. Bài mô phỏng chậm đã chuyển từ FAIL sang PASS.

## Đo Windows

Chạy dotnet run -c Release --project scripts/SmoothCheck. Dùng cửa sổ WPF Pet thật và SQLite trong bộ nhớ. Quan sát thay đổi mốc thời gian VFX trong tối đa 2,8 giây mỗi lượt. Xem smooth-results.txt cạnh SmoothCheck.exe. Phép đo ghi nhận cập nhật logic và số lần thay đổi hoành độ làm tròn, không đo khung vật lý. Mỗi số dưới đây là một lượt đo ở mức Trung bình.

| Chỉ số | Bản cũ | Bản mới |
|---|---|---|
| Fly, cập nhật mỗi giây | 21,33 và 21,22 | 30,03 và 29,49 |
| Fly, số thay đổi hoành độ | 94 và 110 | 135 và 148 |
| Magic, cập nhật mỗi giây | 20,62 và 21,09 | 29,87 và 29,49 |
| Phân vị 95 khoảng cách giữa lần cập nhật Fly | 47 và 47 ms | 47 và 47 ms |
| Phân vị 95 khoảng cách giữa lần cập nhật Magic | 63 và 47 ms | 47 và 47 ms |

Fly và Magic tính mốc tiếp theo theo thời gian từ đầu hoạt ảnh. Fly đặt lại mốc di chuyển khi cất cánh và giảm khoảng chờ khi di chuyển bình thường. Magic dành thêm chỗ cho sóng lan, giảm số lần đổi kích thước cửa sổ. WPF tiếp tục vẽ DrawingGroup khi nội dung thay đổi. Không đổi FPS gốc, thời lượng phép, shader hoặc hình ảnh. Vẫn có khoảng cách giữa các lần cập nhật lớn hơn 33 ms.

## Nghiệm thu e96cdab

34/34 kiểm thử, 3/3 lần EXE --smoke và 2/2 lần --smoke --preview đạt. ZIP đã xác minh 65 tệp. Tài nguyên khớp SHA-256 với Static Pose. Bài kiểm tra riêng ban đầu lỗi restore khi thả tạm dừng trước khi kiểm tra, cho phép chuyển sang tư thế bất kỳ. Giữ tạm dừng đến hết bước xác nhận, không thay EXE. Hai chuyến bay 4,230 và 4,464 giây đạt tối đa 25 và 26 điểm. Giữ mỗi tư thế 32,6 giây. Meditation 2.006 mẫu, Sleep 2.013 mẫu đều ở khung 0, vị trí ổn định. Đạt khi tắt VFX, giảm chất lượng, ẩn và hiện lại. Dùng SQLite tạm hoặc trong bộ nhớ. Chưa thử nhiều màn hình vật lý.
