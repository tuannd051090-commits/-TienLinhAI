# Tiên Linh AI Desktop • Tiểu Thanh Y

Ứng dụng đồng hành Desktop phong cách tiên hiệp cổ phong trên Windows (.NET 10 WPF + WinForms), hoạt động hoàn toàn offline với nhân vật Chibi **Tiểu Thanh Y**, hệ thống tu vi & cảnh giới, tiên cảnh động, tuyệt kỹ pháp thuật, công cụ tập trung và hệ thống âm thanh tiên hiệp nguyên bản.

## Tính năng nổi bật

### 1. Nhân vật & Tu luyện
- Kéo thả Tiểu Thanh Y tự do trên màn hình, nhấp đúp để mở **Hồ sơ & Cài đặt**, nhấp phải hoặc dùng khay hệ thống để điều khiển.
- Tự động tích lũy tu vi khi nhân vật hiển thị hợp lệ (1 giây = 1 điểm tu vi), chia cảnh giới và tầng theo `config/realms.json` (tối đa Đạo Tổ • Tầng 10).
- Mở khóa tiên y, pháp bảo và hiệu ứng đột phá theo từng cảnh giới.
- Tự động tương tác Desktop: đi dạo, chạy, ngự kiếm, thăm icon, đậu trên mép cửa sổ đang hoạt động, đả tọa, đọc sách, ghi chép, ngủ trên mây.

### 2. Tiên Cảnh & Hình nền động
- Hỗ trợ 5 tiên cảnh trong `assets/scenes/`:
  - **Liên Hoa Linh Trì** (`lien-hoa-linh-tri`)
  - **Thanh Vân Tiên Đạo** (`thanh-van-tien-dao`)
  - **Trúc Lâm Tĩnh Viện** (`truc-lam-tinh-vien`)
  - **Nguyệt Cung Tiên Cảnh** (`nguyet-cung-tien-canh`)
  - **Thiên Kiếp Linh Sơn** (`thien-kiep-linh-son`)
- Hỗ trợ thời tiết, chu kỳ ngày/đêm, đồng bộ điều hướng nhân vật trong cảnh và **Scene Editor** trực quan.

### 3. Tuyệt kỹ & Combo Studio
- 3 tuyệt kỹ có hiệu ứng hình ảnh & âm thanh đồng bộ: **Vạn Kiếm Quy Tông**, **Tử Tiêu Thần Lôi**, **Thiên Địa Pháp Tướng**.
- **Combo Studio**: Tự thiết kế chuỗi hành động, thời lượng, tốc độ, hiệu ứng môi trường, âm thanh chiêu thức và lịch tự động kích hoạt.

### 4. Công cụ đồng hành (Năng suất)
- **Linh Lịch**: Lịch âm/dương Việt Nam và nhắc việc theo ngày.
- **Việc hôm nay**: Danh sách công việc tích lũy linh lực khi hoàn thành.
- **Đả tọa tập trung**: Đồng hồ Pomodoro / tập trung cùng Tiểu Thanh Y.
- **Linh Chung**: Báo thức & nhắc nhở kèm hoạt ảnh lắc chuông.
- **Ghi chú** & **Nhật ký tu luyện**: Lưu trữ cục bộ hoàn toàn offline.

### 5. Hệ thống Âm thanh Tiên Linh AI (Offline)
- Tích hợp **31 âm thanh nguyên bản** trong `assets/audio/` (`manifest.json`, `skills_manifest.json`):
  - **Tương tác UI (8 WAV)**: khởi động, nhấn nút, di chuột (throttle 180 ms), mở/đóng bảng, thông báo, thành công, báo lỗi.
  - **Tu luyện (8 WAV)**: tụ khí/đả tọa, kết thúc đả tọa, đột phá cảnh giới, tăng tầng, thành tựu, liên hoa nở, thu thập linh khí, ngự kiếm.
  - **Chiêu thức (10 WAV)**: Kiếm khí, Vạn kiếm quy tông, Liên hoa hộ thể, Thiên lôi, Băng phong, Hỏa cầu, Kết giới, Dịch chuyển tức thời, Triệu hồi linh thú, Hồi phục linh lực.
  - **Nhạc nền thông minh (5 OGG Vorbis)**: Liên Hoa Linh Trì (`lotus_pond`), Tiên Sơn (`mountain_sanctuary`), Thiên Cung (`celestial_palace`), Đêm Tu Luyện (`night_cultivation`), Động Phủ (`immortal_cave`). Nhạc nền phát ngắn hạn với crossfade 1.5 giây khi khởi động, đổi tiên cảnh hoặc khi nhân vật ngồi đả tọa/di chuyển (có cooldown chống lặp).
- Tab **Âm thanh** trong Hồ sơ & Cài đặt cho phép bật/tắt toàn bộ, chỉnh âm lượng tổng và từng nhóm, nghe thử trực tiếp và tự động lưu vào SQLite.

## Dữ liệu & Sao lưu

- Dữ liệu người dùng được lưu cục bộ tại `%LOCALAPPDATA%\TienLinhAI\pet.db` (SQLite).
- Chọn **Cài đặt → Sao lưu tiến trình** trong menu để tạo bản sao lưu (`backup-*.db`).
- Để phục hồi: thoát ứng dụng từ khay hệ thống, đổi tên `pet.db` hiện tại để dự phòng, rồi đổi tên bản sao lưu thành `pet.db`.
- Log lỗi (nếu có) được ghi tại `%LOCALAPPDATA%\TienLinhAI\events.jsonl`.

## Build & Kiểm thử

- Yêu cầu: Windows 10/11 x64, **.NET 10 SDK** (`net10.0-windows`).
- Chạy unit test:
  ```powershell
  dotnet test TienLinhAI.sln
  ```
- Build bản Release:
  ```powershell
  dotnet build TienLinhAI.sln -c Release
  ```
- Xem thêm: [SPEC.md](docs/SPEC.md), [ARCHITECTURE.md](ARCHITECTURE.md), [BUILD.md](BUILD.md), [TESTING.md](TESTING.md), [TASKS.md](TASKS.md), [ASSET_SPEC.md](ASSET_SPEC.md).
