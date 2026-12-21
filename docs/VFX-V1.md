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

## Kết quả bản 6a525b0

Release 0 lỗi, 0 cảnh báo. 30/30 xUnit, cả hai chế độ smoke đạt. Thử 23 trạng thái hai hướng ở tỷ lệ mô phỏng 100, 125, 150%, kể cả tọa độ âm. Windows đọc 28 icon, đậu thành công, bám cửa sổ di chuyển và rời khi đóng. Kiểm tra thứ tự lớp và WindowFromPoint tại một điểm trên vùng hiệu ứng. Bộ đếm dừng khi mở xem thử và khi mô phỏng tín hiệu của phiên riêng. Kiểm tra mốc đột phá với SQLite tạm, không dùng hồ sơ thật.

Đo bằng scripts/Perf, 4 bộ xử lý logic, 200 DIP, đứng tại chỗ, mỗi mẫu 6 giây sau 600 ms khởi động. Các số dưới đây là lần đổi chỉ số khung WPF, không phải số khung vật lý của màn hình. Magic phát VFX 3 giây một lần nên số đo gồm cả phần sau khi hiệu ứng tan. Lượt sơ bộ có 17 bước nhảy Run và 25 Magic trong lúc đo kèm truy vấn GPU. Lượt riêng và lượt cuối không ghi nhận nhảy khung. Không bảo đảm khi máy tải cao. RAM thường trú 152,6–168,3 MiB, tăng so với bản HD V3.1. Dữ liệu lần cuối như sau.

```
Idle CPU=1.88% cores=4 WS=153.6MiB private=90.0MiB changes=0 missed=0 observed=0.00fps max=0.0ms
Run CPU=2.47% cores=4 WS=152.6MiB private=89.1MiB changes=84 missed=0 observed=13.94fps max=96.0ms
Magic CPU=5.19% cores=4 WS=167.9MiB private=102.3MiB changes=60 missed=0 observed=9.96fps max=154.0ms
Run CPU=1.82% cores=4 WS=166.3MiB private=101.3MiB changes=84 missed=0 observed=13.99fps max=87.5ms
Magic CPU=4.68% cores=4 WS=168.3MiB private=103.1MiB changes=60 missed=0 observed=9.98fps max=157.0ms
Idle CPU=0.71% cores=4 WS=158.7MiB private=101.7MiB changes=0 missed=0 observed=0.00fps max=0.0ms
```

Chưa xác minh rò rỉ dài hạn, chuyển màn hình vật lý DPI hỗn hợp, khóa máy thật, nhận chuột tại mọi vị trí taskbar hay chuyển toàn màn hình giữa cảnh. Windows không trả số đo GPU theo tiến trình. Dự án chưa có kết nối AI API/MCP hoạt động để thử hồi quy. TASK-107 giữ trạng thái TESTING.
