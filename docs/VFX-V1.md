# Tiểu Thanh Y • VFX V1 trên Windows x64

## Cài đặt và quay lại bản cũ

Thoát phiên đang chạy từ khay hệ thống. Giải nén toàn bộ ThanhY-VFX-V1-Portable.zip vào một thư mục mới. Giữ thư mục assets cạnh TienLinhAI.exe. Mở EXE để dùng trên Desktop hoặc Preview.cmd để xem riêng. Tránh chép đè phiên bản đang chạy. Để quay lại, thoát rồi mở lại EXE trong thư mục ThanhY-HD-V3.1. Bản sao mã nguồn và tài nguyên trước tích hợp nằm tại dist/Backup-HD-V3.1-before-VFX-ba03fa1.zip.

Cơ sở dữ liệu vẫn ở %LOCALAPPDATA%\TienLinhAI\pet.db. Các lựa chọn VFX nằm trong checkpoint JSON, dùng mặc định khi đọc bản cũ. Có thể sao lưu tiến trình từ khay hệ thống. Không thay thế cơ sở dữ liệu khi cập nhật.

## Điều khiển

- Hồ sơ và cài đặt → Hiệu ứng linh lực. Mặc định Trung bình. Có ba mức chất lượng, độ sáng theo alpha, mật độ hạt, vệt kiếm, sét, giảm chuyển động và tự giảm khi ứng dụng khác toàn màn hình. Cùng màn hình vẫn tự ẩn nhân vật và dừng tính giờ theo quy tắc cũ.
- Xem trước hoạt ảnh từ khay hệ thống hoặc Preview.cmd. Chọn trạng thái, tốc độ, hướng, cỡ ảnh, VFX và nền. Nhấn Từ đầu để xem lại. Xem trước dùng chất lượng Cao, giới hạn cỡ hai cảnh lớn theo diện tích khung. Trên Desktop, kích thước nhân vật độc lập với kích thước hiệu ứng.
- Thay bộ VFX trong assets/characters/thanh-y/vfx rồi chọn Tải lại tài nguyên từ khay. Gói lỗi được ghi vào events.jsonl, bản hợp lệ đã nạp tiếp tục hoạt động. Nếu lỗi ngay lần đầu, nhân vật vẫn chạy không có VFX.

## Kiến trúc

VfxPack giải mã PNG ở luồng nền, kiểm tra đường dẫn, kích thước, khóa thời gian và giới hạn số điểm ảnh. Bitmap được đóng băng và dùng chung. VfxEngine nhận thời gian đơn điệu, trạng thái, hướng, điểm neo và tỷ lệ tiến trình. Nó không có quyền truy cập kho dữ liệu. Có thể mở rộng lựa chọn FxProfile theo cảnh giới, tiên y hoặc pháp bảo trước khi lấy các lớp. Gói V1 dùng một bộ chung.

VfxOverlay dùng hai cửa sổ WPF trong suốt theo biên hình vẽ, không nhận focus hoặc chuột. Hạt và vệt được vẽ sau các lớp gắn cố định trong từng mặt trước hoặc sau theo effects.json. Tọa độ lưu bằng pixel Desktop và đổi sang DIP theo DPI từng cửa sổ. Bộ đệm có giới hạn theo chất lượng. Khi đổi trạng thái, vệt cũ mờ trong tối đa 250 ms. Khi ẩn hoặc khóa thì xóa. Độ sáng sóng Magic và sen vàng được giảm nhẹ để giữ rõ mặt. Magic phát VFX một chu kỳ 3 giây. Đột phá thật do sự kiện vượt cảnh giới của Progress.Tick, checkpoint lưu ngay, hiệu ứng 5 giây rồi chuyển sang Happy. Chế độ yên tĩnh không hiện thông báo.

## Kiểm tra

Chạy dotnet test -c Release trên Windows với SDK .NET 10. Hai lệnh TienLinhAI.exe --smoke và TienLinhAI.exe --smoke --preview dùng thư mục tạm riêng. Lệnh thứ nhất thử lớp Desktop, kiểm tra bộ đếm và lưu 23 ảnh xem trước. Lệnh thứ hai thử thay thế và phục hồi tài nguyên. Các ảnh trong dist/VFX-Checks là ảnh chụp từ WPF, không chứa màn hình riêng của người dùng.
