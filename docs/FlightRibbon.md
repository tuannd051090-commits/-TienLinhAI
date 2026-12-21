# Ngự kiếm gia tốc • FlightRibbon dựng lại

Bản nền Static Pose 92ae16a. Không tìm được bộ FlightRibbon V2 nguyên gốc trong lịch sử Git, các bản phát hành, thư mục tải về, tệp đính kèm hoặc Drive. Bản này triển khai lại chức năng theo mô tả. Không thể xác nhận giống từng tham số hoặc hình ảnh của V2 cũ.

Chỉ Fly dùng đường cong 6t⁵ − 15t⁴ + 10t³ để tăng tốc và hãm ở hai đầu hành trình. Giữ nguyên quãng đường, thời lượng, điểm đến và điều kiện tu luyện. FlightRibbon lưu tối đa 64 mẫu theo vị trí đuôi kiếm trên màn hình. Vệt sáng có lõi và các lớp màu thay đổi độ rộng theo tốc độ, lưu tối đa 820 ms. Khi đổi hướng hoặc chuyển DPI, vệt cũ tách khỏi đường mới. Khi rời Fly, vệt được dọn để không chồng lên tư thế sau. Sao nhỏ và điểm sáng trên kiếm dùng cấu hình cũ. Tùy chọn Vệt ngự kiếm, mật độ, chất lượng, độ sáng, giảm chuyển động và tắt VFX vẫn áp dụng.

Dùng thư mục dist/ThanhY-FlightRibbon, giữ assets bên cạnh EXE. Thoát ứng dụng cũ trong khay trước khi mở. Dùng Preview.cmd để xem Fly hoặc chọn Ngự kiếm ở khay hệ thống. Muốn quay lại, thoát rồi mở lại bản dist/ThanhY-StaticPose. Bản sao mã nguồn trước nâng cấp ở dist/Before-FlightRibbon-92ae16a.zip.

## Kiểm thử 16fcdf6

Release Windows x64 đạt 32/32 kiểm thử. Đã đối chiếu SHA-256 toàn bộ tài nguyên với Static Pose. Hai chuyến bay cửa sổ WPF thật dùng SQLite trong bộ nhớ đạt tối đa 18 điểm lưu đồng thời. Bay trái 4,17 giây đến Meditation, bay phải 4,486 giây đến Sleep. Sau mỗi chuyến tạm dừng di chuyển, theo dõi 32,6 giây. 1.596 mẫu Meditation và 1.893 mẫu Sleep giữ đúng khung 0 và vị trí. Đã thử tắt hiệu ứng, chất lượng thấp, ẩn rồi hiện. Lần chạy EXE đầu báo InvalidOperationException trong CheckEffects, chưa xác định nguyên nhân. Chạy riêng lại cùng EXE đạt cả --smoke và --smoke --preview. Chưa thử trên nhiều màn hình vật lý.
