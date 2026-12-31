# Theo dõi công việc
## TASK-000: Kiểm tra môi trường

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | — | DONE | CHANGELOG.md | Release đạt | 4 xUnit + smoke đạt | 1e0987f | —

- [x] Kiểm tra phiên bản Windows.
- [x] Kiểm tra .NET SDK.
- [x] Kiểm tra Git.
- [x] Kiểm tra công cụ build.
- [x] Kiểm tra khả năng chạy WPF.
- [x] Kiểm tra các AI CLI hiện có.
- [x] Xác định thư mục dự án.
- [x] Không thay đổi các dự án khác trên máy tính.


## TASK-001: Khởi tạo mã nguồn

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-000 | DONE | src, tests | Release đạt | 4 xUnit + smoke đạt | 1e0987f | —

- [x] Tạo Git repository riêng.
- [x] Tạo .NET Solution.
- [x] Khởi tạo các project.
- [x] Thiết lập Dependency Injection.
- [x] Thiết lập MVVM.
- [x] Thiết lập Structured Logging.
- [x] Thiết lập SQLite.
- [x] Thiết lập hệ thống cấu hình.
- [x] Thiết lập xử lý exception.
- [x] Thiết lập unit test.
- [x] Thiết lập integration test.


## TASK-002: Tạo tài liệu dự án

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-001 | DONE | docs, *.md | Release đạt | 4 xUnit + smoke đạt | 1e0987f | —

- [x] README.md.
- [x] AGENTS.md.
- [x] ARCHITECTURE.md.
- [x] ROADMAP.md.
- [x] TASKS.md.
- [x] CHANGELOG.md.
- [x] SECURITY.md.
- [x] TESTING.md.
- [x] BUILD.md.

### Nghiệm thu giai đoạn 0

Solution build thành công, cấu trúc mã nguồn rõ ràng, có Git và hệ thống theo dõi công việc.

---

# IV. GIAI ĐOẠN 1 — DESKTOP PET ENGINE

**Mục tiêu:** Tiểu Thanh Y xuất hiện thực sự trên Desktop Windows và có thể tự hoạt động.


## TASK-101: Thiết kế nhân vật

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-002 | TESTING | assets/characters/thanh-y | Release đạt | 23 sheet, 95 khung hai hướng | 1270ceb | Bố cục bất đối xứng có thể lệch tâm khi lật

Sử dụng ảnh concept Chibi đã được cung cấp.

Yêu cầu:

- Tóc đen dài.
- Mắt tím long lanh.
- Tiên y trắng tím.
- Trâm cài tóc.
- Dải lụa.
- Linh kiếm.
- Phong cách Chibi tu tiên đáng yêu.
- Giữ nguyên nhận diện nhân vật trong mọi hoạt ảnh.
- Nền trong suốt.
- Chiều cao mặc định 180–220 pixel.
- Cho phép thay đổi kích thước.

Công việc:

- [x] Tạo Character Manifest.
- [x] Tạo cấu trúc quản lý Sprite.
- [x] Tạo cấu trúc quản lý Animation.
- [x] Tạo hệ thống layer trang phục.
- [x] Tạo hệ thống layer tóc.
- [x] Tạo hệ thống layer pháp bảo.
- [x] Tạo hệ thống biểu cảm.
- [ ] Tạo điểm neo cho tay, chân và linh kiếm.
- [x] Tạo tài nguyên placeholder có thể thay thế.
- [x] Chuẩn hóa định dạng tài nguyên nhân vật.

Không sử dụng ảnh tĩnh di chuyển qua lại làm sản phẩm hoàn chỉnh.


## TASK-102: Cửa sổ Desktop Pet

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-101 | TESTING | Program.cs | Release đạt | smoke chung, còn thử tay | 1e0987f | DPI hỗn hợp, xuyên chuột cần thử

- [x] Cửa sổ không viền.
- [x] Nền trong suốt.
- [ ] Always-on-top tùy chọn.
- [ ] Không xuất hiện trên Taskbar.
- [ ] Không tự chiếm focus.
- [ ] Click-through vùng trong suốt.
- [ ] Click-through toàn bộ nhân vật.
- [ ] Kéo thả nhân vật.
- [ ] Thay đổi kích thước.
- [ ] Thay đổi độ trong suốt.
- [ ] Giới hạn trong vùng màn hình.
- [ ] Hỗ trợ nhiều màn hình.
- [ ] Hỗ trợ DPI Scaling.
- [ ] Nhớ vị trí sau khi khởi động lại.


## TASK-103: Animation Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-102 | TESTING | animations.json, Program.cs, JumpPoseTests.cs | Release x64 đạt | 35/35, EXE và Preview đạt, duỗi chân sau 163 ms và chùng gối 135 ms khi đáp lên icon, giữ Static Pose | a6e6a33 | Thời gian có thể thay đổi theo tải máy, chưa thử DPI hỗn hợp

Triển khai các trạng thái:

| Animation | Mô tả |
|---|---|
| Idle | Đứng yên, thở nhẹ |
| Blink | Chớp mắt |
| Walk | Đi bộ |
| Run | Chạy |
| Jump | Nhảy |
| Fall | Rơi |
| Landing | Tiếp đất |
| Fly | Ngự kiếm |
| Sit | Ngồi |
| Climb | Leo trèo |
| Meditation | Đả tọa |
| Sleep | Ngủ trên mây |
| Magic | Thi triển pháp thuật |
| Happy | Vui vẻ |
| Angry | Phụng phịu |
| Sad | Buồn |
| Thinking | Suy nghĩ |
| Talking | Trò chuyện |
| Dragged | Bị kéo |
| Working | Làm việc |
| Celebration | Chúc mừng |
| Error | Gặp lỗi |
| Breakthrough | Đột phá |

Công việc:

- [x] Animation Controller.
- [x] Sprite Sheet Loader.
- [x] Frame Scheduler.
- [x] Animation Transition.
- [x] Animation Loop.
- [ ] Animation Priority.
- [x] Lật hướng nhân vật.
- [ ] Đồng bộ vị trí với hoạt ảnh.
- [ ] Hỗ trợ 30–60 FPS.
- [ ] Giảm FPS khi nghỉ.
- [x] Kiểm tra tài nguyên thiếu hoặc lỗi.


## TASK-104: Desktop Interaction Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-103 | TESTING | Native.cs | Release đạt | Đọc 58 icon | a53569f | Chưa thử nhiều desktop ảo

- [x] Nhận diện vị trí icon Desktop.
- [x] Đọc tên icon.
- [x] Nhận diện kích thước icon.
- [ ] Nhận diện Taskbar.
- [ ] Nhận diện cửa sổ đang mở.
- [ ] Nhận diện cửa sổ đang hoạt động.
- [x] Nhận diện mép cửa sổ.
- [x] Nhận diện vị trí chuột.
- [x] Nhận diện vùng màn hình khả dụng.
- [ ] Nhận diện ứng dụng toàn màn hình.
- [x] Theo dõi thay đổi vị trí cửa sổ.
- [ ] Theo dõi thay đổi cấu hình màn hình.
- [ ] Xây dựng phương án dự phòng nếu không đọc được icon.

Ưu tiên Windows UI Automation và Win32 API.

Không tự ý xóa, di chuyển hoặc mở icon.


## TASK-105: Movement Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-104 | IN_PROGRESS | Interaction.cs, Route.cs | Release đạt | 5 ca xUnit và cửa sổ thật | a53569f | Chưa thử icon bị đổi tên và leo nhiều DPI

- [ ] Đi bộ trên Taskbar.
- [ ] Chạy giữa các icon.
- [ ] Nhảy từ icon này sang icon khác.
- [x] Ngồi trên icon.
- [ ] Leo lên mép cửa sổ.
- [x] Đi bộ trên mép cửa sổ.
- [x] Ngồi đung đưa chân.
- [x] Ngự kiếm phi hành.
- [ ] Tìm vị trí nghỉ ngơi.
- [ ] Tránh vượt khỏi màn hình.
- [ ] Chuyển giữa nhiều màn hình.
- [ ] Xử lý trọng lực và tiếp đất.
- [ ] Tìm đường đơn giản.
- [ ] Xử lý khi cửa sổ hoặc icon thay đổi vị trí.


## TASK-106: Behavior Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-105 | IN_PROGRESS | Routine.cs, Program.cs | Release đạt | xUnit, chuyển trạng thái trong EXE | 5e89700 | Chưa có tùy chỉnh tính cách và tần suất

- [x] Tự lựa chọn hành động.
- [x] Tự đi dạo.
- [ ] Tự nghỉ ngơi.
- [x] Tự đả tọa.
- [x] Tự ngủ.
- [x] Tự khám phá icon.
- [ ] Đuổi theo chuột.
- [ ] Né tránh chuột.
- [ ] Phản ứng khi được nhấp.
- [ ] Phản ứng khi được kéo.
- [ ] Phản ứng khi người dùng không hoạt động.
- [ ] Chế độ yên tĩnh.
- [ ] Tùy chỉnh tần suất tương tác.
- [ ] Tùy chỉnh tính cách.

Hành vi sử dụng logic local, không gọi AI.


## TASK-107: Particle Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-106 | TESTING | VfxPack.cs, VfxEngine.cs, VfxOverlay.cs, Profile.cs, vfx/ | Release x64 đạt | 30 PNG, 23 trạng thái, hai hướng, 3 tỷ lệ DPI mô phỏng, kiểm tra lớp Windows | 6a525b0 | Chưa xác nhận nhiều màn hình vật lý và GPU

- [x] Hiệu ứng linh khí.
- [x] Hiệu ứng hoa sen.
- [x] Hiệu ứng kiếm khí.
- [x] Hiệu ứng ngự kiếm.
- [x] Hiệu ứng trái tim.
- [x] Hiệu ứng đám mây.
- [x] Hiệu ứng ánh sáng.
- [x] Hiệu ứng pháp trận.
- [x] Hiệu ứng thiên lôi.
- [x] Tùy chỉnh chất lượng hiệu ứng.


## TASK-108: System Tray

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-107 | IN_PROGRESS | Profile.cs | Release đạt | smoke chung, còn thử tay | 1e0987f | chưa chạy cùng Windows, hỏi đáp chờ giai đoạn 3

- [ ] Biểu tượng ứng dụng.
- [x] Hiện/ẩn nhân vật.
- [ ] Tạm dừng hành vi.
- [ ] Chế độ yên tĩnh.
- [ ] Mở cài đặt.
- [x] Mở hồ sơ nhân vật.
- [ ] Mở cửa sổ hỏi đáp.
- [ ] Thoát ứng dụng.
- [ ] Khởi động cùng Windows.
- [ ] Chống chạy nhiều phiên ứng dụng.

### Nghiệm thu giai đoạn 1

- Nhân vật chạy thực tế trên Desktop.
- Nền trong suốt.
- Có hoạt ảnh chuyển động.
- Có tương tác icon và cửa sổ.
- Có thể kéo thả.
- Không cản trở công việc.
- Hoạt động offline.
- Có bản EXE thử nghiệm.

---

# V. GIAI ĐOẠN 2 — HỆ THỐNG TU LUYỆN

**Mục tiêu:** Nhân vật tự trưởng thành dựa trên tổng thời gian xuất hiện thực tế trên màn hình.


## TASK-201: On-Screen Time Tracker

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-108 | TESTING | Progress.cs, Program.cs, VfxCheck.cs | Release đạt | Dừng tính khi ẩn, xem thử và nhận tín hiệu preview riêng | 6a525b0 | Chưa thử khóa và ngủ thật

Nguyên tắc:

**1 giây xuất hiện trên màn hình = 1 điểm tu vi.**

Không tính theo số tin nhắn, số lần nhấp chuột, số nhiệm vụ AI hoặc số token.

Điều kiện tính thời gian:

| Trạng thái | Tính tu vi |
|---|---|
| Đi bộ | Có |
| Chạy | Có |
| Ngự kiếm | Có |
| Đả tọa | Có |
| Ngủ | Có |
| Tương tác icon | Có |
| Trò chuyện | Có |
| Không thao tác nhưng nhân vật vẫn hiển thị | Có |
| Nhân vật bị ẩn | Không |
| Màn hình tắt | Không |
| Windows bị khóa | Không |
| Sleep/Hibernate | Không |
| Ứng dụng đã đóng | Không |
| Nhân vật ngoài màn hình | Không |
| Nhân vật bị che khuất hoàn toàn | Không |
| Tự ẩn khi chơi game | Không |

Công việc:

- [x] Sử dụng monotonic clock.
- [x] Theo dõi thời gian phiên hiện tại.
- [ ] Theo dõi thời gian trong ngày.
- [x] Theo dõi tổng thời gian.
- [ ] Theo dõi trạng thái hiển thị.
- [ ] Theo dõi khóa/mở khóa Windows.
- [ ] Theo dõi màn hình bật/tắt.
- [ ] Theo dõi Sleep/Resume.
- [ ] Theo dõi Hibernate.
- [ ] Không tính trùng nhiều màn hình.
- [ ] Không tính trùng nhiều phiên ứng dụng.
- [ ] Chống sai lệch khi thay đổi giờ hệ thống.
- [x] Không cộng thời gian offline.
- [ ] Tự động lưu mỗi 30 giây.
- [ ] Lưu khi trạng thái hiển thị thay đổi.
- [ ] Khôi phục checkpoint sau crash.
- [ ] Ghi rõ giới hạn kỹ thuật khi không thể xác minh tình trạng che khuất.


## TASK-202: Cultivation Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-201 | TESTING | Progress.cs, realms.json | Release đạt | xUnit đạt | 1e0987f | cần kiểm thử phiên dài

Triển khai cảnh giới:

| Cảnh giới | Tổng giờ On-Screen |
|---|---:|
| Luyện Khí | 0 |
| Trúc Cơ | 8 |
| Kim Đan | 40 |
| Nguyên Anh | 120 |
| Hóa Thần | 240 |
| Luyện Hư | 480 |
| Hợp Thể | 720 |
| Đại Thừa | 1440 |
| Độ Kiếp | 2160 |
| Chân Tiên | 2880 |
| Huyền Tiên | 4320 |
| Kim Tiên | 5760 |
| Thái Ất Kim Tiên | 8640 |
| Đại La Kim Tiên | 11520 |
| Đạo Tổ | 17280 |

Mỗi cảnh giới mặc định có 10 tầng.

Công việc:

- [x] Tính tu vi.
- [x] Tính cảnh giới.
- [x] Tính tầng hiện tại.
- [x] Tính thời gian còn lại.
- [x] Tự động tăng tầng.
- [ ] Tự động đột phá.
- [ ] Hỗ trợ vượt nhiều tầng.
- [x] Quản lý lịch sử đột phá.
- [ ] Quản lý phần thưởng.
- [x] Đọc cấu hình cảnh giới từ JSON.
- [ ] Hỗ trợ bổ sung cảnh giới mới.
- [ ] Tạo nguồn thời gian giả lập phục vụ kiểm thử.


## TASK-203: Breakthrough Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-202 | TESTING | RealmEffects.cs, VfxOverlay.cs, RealmCenterTests.cs, effects.json | Release x64 đạt | 52/52, EXE smoke đạt, 14 cảnh giới 8 giây, hai hướng trong test, đo trên Windows tâm lệch 0 và vùng vẽ ổn định | 8c328f1 | Chưa đo trên nhiều màn hình vật lý

- [x] Phát hiện đủ điều kiện đột phá.
- [ ] Tìm vị trí thích hợp.
- [x] Hoạt ảnh đả tọa.
- [x] Hiệu ứng hội tụ linh khí.
- [x] Hiệu ứng pháp trận.
- [x] Hiệu ứng thiên kiếp.
- [ ] Hiệu ứng đột phá.
- [ ] Hiển thị cảnh giới mới.
- [x] Mở khóa phần thưởng.
- [x] Lưu dữ liệu ngay lập tức.
- [ ] Hoãn hiệu ứng khi đang làm việc toàn màn hình.
- [ ] Không chiếm focus.

Đột phá tự động, không yêu cầu vật phẩm hoặc API AI.


## TASK-204: Trang phục

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-203 | IN_PROGRESS | Profile.cs, Fairy.xaml.cs | Release đạt | Đọc lại trang bị sau đột phá | a53569f | Bốn màu và họa tiết, chưa nhập gói

- [ ] Hệ thống Inventory.
- [x] Trang phục mặc định.
- [ ] Trang phục theo cảnh giới.
- [ ] Hệ thống kiểu tóc.
- [ ] Trâm cài tóc.
- [ ] Phụ kiện.
- [ ] Dải lụa.
- [x] Thay đổi màu sắc.
- [ ] Xem trước trang phục.
- [x] Thay trang phục.
- [ ] Lưu bộ trang phục yêu thích.
- [ ] Nhập gói trang phục mới.

Trang phục phải giữ nguyên nhận diện nhân vật.


## TASK-205: Pháp bảo

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-204 | TESTING | FlightRibbon.cs, SwordPath.cs, flight-vfx.json, CharacterRenderer.cs | Release x64 đạt | 52/52, hai lượt cuối 4 chuyến chéo có xung, duỗi chân và đáp đúng, 22 cấu hình VFX giữ nguyên | 4f54161 | Một lần kiểm tra điểm đáp không đạt khi đóng gói, chưa xác định nguyên nhân

- [x] Linh kiếm cơ bản.
- [ ] Linh kiếm cao cấp.
- [ ] Pháp luân.
- [ ] Hồ lô.
- [ ] Ngọc bội.
- [ ] Liên hoa.
- [ ] Thần khí.
- [ ] Hiệu ứng phi hành riêng.
- [ ] Hiệu ứng pháp thuật riêng.
- [ ] Hệ thống mở khóa pháp bảo.
- [ ] Hệ thống trang bị pháp bảo.


## TASK-206: Pháp thuật

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-205 | TESTING | VfxOverlay.cs, effects.json, SealTests.cs | Release đạt | 50/50, EXE đạt, 549 mẫu hai hướng giữ tâm pháp trận và gốc cửa sổ ổn định | 37cbad1 | Chưa đo nhiều màn hình DPI khác nhau

- [ ] Kiếm khí.
- [ ] Băng liên thuật.
- [ ] Hỏa liên thuật.
- [ ] Linh khí hộ thể.
- [ ] Triệu hồi mây.
- [ ] Dịch chuyển.
- [ ] Pháp trận.
- [x] Hiệu ứng thiên lôi.
- [ ] Mở khóa pháp thuật theo cảnh giới.
- [ ] Điều chỉnh tần suất thi triển.


## TASK-207: Hồ sơ tu luyện

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-206 | TESTING | Profile.cs | Release đạt | Mở hồ sơ khi vượt mốc | a53569f | Cần kiểm tra bố cục DPI cao

Giao diện hiển thị:

- [x] Tên nhân vật.
- [x] Ảnh đại diện.
- [ ] Cảnh giới.
- [ ] Tầng hiện tại.
- [x] Tổng tu vi.
- [ ] Tổng giờ On-Screen.
- [x] Thời gian hôm nay.
- [x] Thời gian phiên hiện tại.
- [x] Thanh tiến trình.
- [x] Thời gian đến tầng tiếp theo.
- [x] Thời gian đến cảnh giới tiếp theo.
- [x] Phần thưởng tiếp theo.
- [x] Lịch sử đột phá.
- [ ] Trang phục đã mở khóa.
- [ ] Pháp bảo đã mở khóa.
- [x] Trạng thái bộ đếm.
- [x] Nguyên nhân tạm dừng tính tu vi.


## TASK-208: Lưu dữ liệu tu luyện

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-207 | IN_PROGRESS | Store.cs | Release đạt | xUnit đạt | 1e0987f | chưa có giao diện khôi phục

- [x] SQLite schema.
- [x] Transaction.
- [x] Checkpoint.
- [ ] Migration.
- [x] Backup.
- [ ] Restore.
- [ ] Chống cộng trùng thời gian.
- [ ] Khôi phục sau crash.
- [ ] Kiểm tra dữ liệu không hợp lệ.

### Nghiệm thu giai đoạn 2

- Tu vi tăng đúng theo thời gian On-Screen.
- Không tăng khi nhân vật bị ẩn hoặc máy tính ngủ.
- Tự động tăng tầng.
- Tự động đột phá.
- Mở khóa trang phục và pháp bảo.
- Lưu tiến trình sau khi khởi động lại.
- Hoạt động hoàn toàn offline.
- Có bản Desktop Pet hoàn chỉnh để sử dụng hằng ngày.

---

# VI. GIAI ĐOẠN 3 — AI ASSISTANT


## TASK-301: AI Provider Manager

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-208 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

Hỗ trợ:

- [ ] OpenAI.
- [ ] Google Gemini.
- [ ] Anthropic Claude.
- [ ] OpenRouter.
- [ ] DeepSeek.
- [ ] Groq.
- [ ] Ollama.
- [ ] LM Studio.
- [ ] Custom OpenAI-compatible API.

Mỗi Provider hỗ trợ cấu hình:

- Base URL.
- API Key.
- Model ID.
- Temperature.
- Max Tokens.
- Timeout.
- Retry.
- Streaming.
- Vision.
- Tool Calling.
- Mức ưu tiên.
- Ngân sách.


## TASK-302: Quản lý API Key

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-301 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Mã hóa bằng Windows DPAPI.
- [ ] Thêm API Key.
- [ ] Sửa API Key.
- [ ] Xóa API Key.
- [ ] Kiểm tra kết nối.
- [ ] Tải danh sách model nếu được hỗ trợ.
- [ ] Không hiển thị API Key đầy đủ.
- [ ] Không ghi API Key vào log.
- [ ] Không đưa API Key vào Git.


## TASK-303: AI Router

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-302 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Chọn model thủ công.
- [ ] Tự chọn model.
- [ ] Chế độ ưu tiên tốc độ.
- [ ] Chế độ ưu tiên chất lượng.
- [ ] Chế độ tiết kiệm.
- [ ] Chế độ chỉ dùng model miễn phí.
- [ ] Chế độ chỉ dùng AI local.
- [ ] Phân loại yêu cầu.
- [ ] Kiểm tra khả năng xử lý ảnh.
- [ ] Kiểm tra khả năng gọi công cụ.
- [ ] Retry có giới hạn.
- [ ] Xử lý lỗi 429.
- [ ] Xử lý timeout.
- [ ] Fallback sang model dự phòng.
- [ ] Hiển thị model thực tế.
- [ ] Không tự chuyển sang model trả phí ngoài quyền đã cấp.


## TASK-304: Chat UI

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-303 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Nhấp đúp nhân vật để mở chat.
- [ ] Cửa sổ hỏi đáp nhanh.
- [ ] Chọn model.
- [ ] Streaming.
- [ ] Markdown.
- [ ] Code Highlight.
- [ ] Sao chép code.
- [ ] Sao chép câu trả lời.
- [ ] Dừng phản hồi.
- [ ] Tạo lại câu trả lời.
- [ ] Chỉnh sửa câu hỏi.
- [ ] Hội thoại mới.
- [ ] Lịch sử hội thoại.
- [ ] Tìm kiếm hội thoại.
- [ ] Xóa hội thoại.
- [ ] Xuất hội thoại.
- [ ] Chuyển hội thoại thành nhiệm vụ Agent.


## TASK-305: Đọc ảnh và tài liệu

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-304 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Chụp vùng màn hình.
- [ ] Đính kèm ảnh.
- [ ] Kéo thả ảnh.
- [ ] Đọc PDF.
- [ ] Đọc Word.
- [ ] Đọc Excel.
- [ ] Đọc TXT.
- [ ] Đọc Markdown.
- [ ] Đọc mã nguồn.
- [ ] Xử lý clipboard.
- [ ] Kiểm tra kích thước file.
- [ ] Kiểm tra giới hạn model.
- [ ] Xác nhận phạm vi dữ liệu gửi ra ngoài.


## TASK-306: Global Hotkeys

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-305 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Mở hỏi đáp nhanh.
- [ ] Chụp màn hình.
- [ ] Dịch văn bản.
- [ ] Phân tích clipboard.
- [ ] Ẩn/hiện nhân vật.
- [ ] Mở trung tâm giao việc.
- [ ] Tùy chỉnh phím tắt.
- [ ] Phát hiện xung đột phím tắt.


## TASK-307: AI Character Integration

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-306 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Hoạt ảnh suy nghĩ khi gửi câu hỏi.
- [ ] Hoạt ảnh trò chuyện khi streaming.
- [ ] Hoạt ảnh vui vẻ khi hoàn thành.
- [ ] Hoạt ảnh lỗi khi API thất bại.
- [ ] Lời thoại theo tính cách.
- [ ] Bong bóng hội thoại.
- [ ] Thông báo kết quả.
- [ ] Không làm gián đoạn hoạt ảnh Desktop.


## TASK-308: Token và chi phí

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-307 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Thống kê token đầu vào.
- [ ] Thống kê token đầu ra.
- [ ] Thống kê theo model.
- [ ] Thống kê theo ngày.
- [ ] Thống kê theo tháng.
- [ ] Thống kê chi phí thực tế nếu API cung cấp.
- [ ] Phân biệt chi phí ước tính.
- [ ] Giới hạn ngân sách.
- [ ] Cảnh báo vượt ngân sách.

### Nghiệm thu giai đoạn 3

Hỏi đáp AI thực tế, chuyển model, streaming, đọc ảnh, đọc tài liệu, lưu lịch sử và fallback khi API lỗi.

---

# VII. GIAI ĐOẠN 4 — AI AGENT HUB


## TASK-401: Agent Framework

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-308 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

Xây dựng interface chung cho Agent.

- [ ] Detect.
- [ ] Connect.
- [ ] Validate.
- [ ] Execute.
- [ ] Cancel.
- [ ] Resume.
- [ ] GetStatus.
- [ ] GetResult.
- [ ] StreamEvents.
- [ ] Capability Discovery.
- [ ] Permission Handling.


## TASK-402: Codex Adapter

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-401 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

Ưu tiên tích hợp Codex trước các Agent khác.

- [ ] Nghiên cứu tài liệu Codex chính thức hiện hành.
- [ ] Kiểm tra Codex SDK.
- [ ] Kiểm tra Codex App Server.
- [ ] Kiểm tra Codex CLI.
- [ ] Phát hiện Codex đã cài đặt.
- [ ] Kiểm tra trạng thái đăng nhập.
- [ ] Tận dụng xác thực hiện có nếu được hỗ trợ.
- [ ] Chọn thư mục dự án.
- [ ] Chọn model nếu được hỗ trợ.
- [ ] Gửi nhiệm vụ.
- [ ] Nhận sự kiện thực thi.
- [ ] Hiển thị nội dung đang xử lý.
- [ ] Hiển thị file đã chỉnh sửa.
- [ ] Hiển thị kết quả build/test.
- [ ] Lưu Thread ID hoặc Session ID.
- [ ] Tiếp tục phiên.
- [ ] Hủy nhiệm vụ.
- [ ] Xử lý yêu cầu phê duyệt.
- [ ] Xử lý lỗi và hạn mức.


## TASK-403: Antigravity Adapter

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-402 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Nghiên cứu CLI/SDK/API chính thức.
- [ ] Xác minh phương thức thực thi được hỗ trợ.
- [ ] Phát hiện Antigravity đã cài.
- [ ] Kiểm tra xác thực.
- [ ] Chọn thư mục dự án.
- [ ] Gửi nhiệm vụ.
- [ ] Nhận tiến trình.
- [ ] Nhận kết quả.
- [ ] Hủy nhiệm vụ nếu được hỗ trợ.
- [ ] Tiếp tục phiên nếu được hỗ trợ.
- [ ] Hiển thị rõ các giới hạn.

Không sử dụng lệnh hoặc tham số CLI chưa được xác minh.


## TASK-404: Claude Code Adapter

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-403 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Phát hiện Claude Code.
- [ ] Kiểm tra xác thực.
- [ ] Gửi nhiệm vụ.
- [ ] Chọn workspace.
- [ ] Theo dõi tiến trình.
- [ ] Nhận kết quả.
- [ ] Hủy nhiệm vụ.
- [ ] Tiếp tục phiên.
- [ ] Xử lý quyền và phê duyệt.


## TASK-405: ChatGPT Integration

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-404 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Tích hợp OpenAI API.
- [ ] Phân biệt ChatGPT, OpenAI API và Codex.
- [ ] Hỗ trợ nhiệm vụ phân tích.
- [ ] Hỗ trợ nhiệm vụ lập kế hoạch.
- [ ] Hỗ trợ nghiên cứu nếu API cung cấp công cụ tương ứng.
- [ ] Hỗ trợ tổng hợp kết quả Agent.
- [ ] Nghiên cứu phương thức kết nối ChatGPT chính thức.
- [ ] Không giả định có thể gửi trực tiếp prompt vào cuộc trò chuyện ChatGPT đang mở.


## TASK-406: n8n Adapter

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-405 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Thêm kết nối n8n.
- [ ] Cấu hình Base URL.
- [ ] Cấu hình xác thực.
- [ ] Cấu hình Webhook.
- [ ] Quản lý danh sách workflow.
- [ ] Khai báo tham số.
- [ ] Gọi workflow.
- [ ] Nhận kết quả.
- [ ] Theo dõi execution nếu được hỗ trợ.
- [ ] Hiển thị lỗi.
- [ ] Lưu lịch sử.


## TASK-407: Custom Agent

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-406 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] CLI Adapter.
- [ ] HTTP Adapter.
- [ ] Webhook Adapter.
- [ ] MCP Adapter.
- [ ] Local Service Adapter.
- [ ] Khai báo tham số.
- [ ] Khai báo khả năng.
- [ ] Kiểm tra kết nối.
- [ ] Quản lý quyền.
- [ ] Quản lý timeout.


## TASK-408: Project Manager

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-407 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Thêm dự án local.
- [ ] Thêm Git repository.
- [ ] Thêm GitHub repository.
- [ ] Quản lý workspace.
- [ ] Chọn branch.
- [ ] Đọc AGENTS.md.
- [ ] Lưu hướng dẫn riêng.
- [ ] Lưu lệnh build.
- [ ] Lưu lệnh test.
- [ ] Chọn Agent mặc định.
- [ ] Quản lý quyền dự án.
- [ ] Lịch sử nhiệm vụ.


## TASK-409: Task Manager

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-408 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Hàng đợi SQLite.
- [ ] Tạo Task ID.
- [ ] Giao nhiệm vụ.
- [ ] Chọn Agent.
- [ ] Chọn dự án.
- [ ] Đặt ưu tiên.
- [ ] Chạy tuần tự.
- [ ] Chạy song song.
- [ ] Theo dõi trạng thái.
- [ ] Nhật ký realtime.
- [ ] Hủy nhiệm vụ.
- [ ] Retry có giới hạn.
- [ ] Tiếp tục nhiệm vụ.
- [ ] Khôi phục sau khởi động lại.
- [ ] Quản lý nhiệm vụ phụ thuộc.
- [ ] Thông báo hoàn thành.

Trạng thái:

Pending, Queued, Running, WaitingApproval, WaitingDependency, Completed, Failed, Cancelled, Interrupted.

Không hiển thị phần trăm tiến độ giả.


## TASK-410: Agent Orchestrator

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-409 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Phân tích yêu cầu.
- [ ] Chia nhỏ công việc.
- [ ] Tự chọn Agent.
- [ ] Giao việc tuần tự.
- [ ] Giao việc song song.
- [ ] Chuyển kết quả giữa Agent.
- [ ] Agent lập kế hoạch.
- [ ] Agent lập trình.
- [ ] Agent kiểm tra mã nguồn.
- [ ] Agent kiểm thử.
- [ ] Agent tổng hợp kết quả.
- [ ] Giới hạn số vòng sửa lỗi.
- [ ] Giới hạn chi phí.
- [ ] Giới hạn độ sâu giao việc.
- [ ] Ngăn vòng lặp giao nhiệm vụ vô hạn.


## TASK-411: Git Coordination

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-410 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Kiểm tra trạng thái Git.
- [ ] Tạo branch riêng.
- [ ] Tạo worktree riêng.
- [ ] Cô lập nhiệm vụ.
- [ ] Phát hiện xung đột.
- [ ] Hiển thị diff.
- [ ] Tổng hợp kết quả.
- [ ] Không tự merge hoặc push ngoài quyền đã cấp.


## TASK-412: Trung tâm giao việc

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-411 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

Giao diện gồm:

- [ ] Danh sách Agent.
- [ ] Trạng thái kết nối.
- [ ] Danh sách dự án.
- [ ] Ô nhập nhiệm vụ.
- [ ] Chọn Agent thủ công.
- [ ] Tự chọn Agent.
- [ ] Danh sách nhiệm vụ.
- [ ] Nhật ký trực tiếp.
- [ ] Kết quả.
- [ ] File thay đổi.
- [ ] Nút hủy.
- [ ] Nút tiếp tục.
- [ ] Nút thử lại.
- [ ] Quản lý phê duyệt.
- [ ] Thống kê nhiệm vụ.

### Nghiệm thu giai đoạn 4

Có thể nhập yêu cầu:

"Giao cho Codex kiểm tra và sửa lỗi dự án."

Ứng dụng phải thực sự gửi nhiệm vụ đến Codex, nhận tiến trình, lưu kết quả và thông báo thông qua nhân vật.

---

# VIII. GIAI ĐOẠN 5 — MCP CLIENT VÀ MCP SERVER


## TASK-501: MCP Client

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-412 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Hỗ trợ stdio.
- [ ] Hỗ trợ Streamable HTTP.
- [ ] Import cấu hình JSON.
- [ ] Thêm MCP Server.
- [ ] Sửa cấu hình.
- [ ] Xóa cấu hình.
- [ ] Bật/tắt server.
- [ ] Kiểm tra kết nối.
- [ ] Tool Discovery.
- [ ] Resource Discovery.
- [ ] Prompt Discovery.
- [ ] Tool Execution.
- [ ] Quản lý timeout.
- [ ] Quản lý xác thực.
- [ ] Quản lý quyền từng tool.
- [ ] Nhật ký thực thi.


## TASK-502: MCP Server

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-501 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

Cung cấp các tool:

| Tool | Chức năng |
|---|---|
| list_agents | Liệt kê Agent |
| list_projects | Liệt kê dự án |
| dispatch_task | Giao nhiệm vụ |
| get_task_status | Kiểm tra trạng thái |
| get_task_result | Lấy kết quả |
| cancel_task | Hủy nhiệm vụ |
| continue_task | Tiếp tục nhiệm vụ |
| list_tasks | Liệt kê nhiệm vụ |
| notify_user | Thông báo người dùng |
| call_workflow | Gọi n8n |
| get_character_status | Đọc trạng thái nhân vật |
| set_character_action | Điều khiển hoạt ảnh |
| get_cultivation_status | Đọc tiến trình tu luyện |

Công việc:

- [ ] MCP Server local.
- [ ] Tool Schema.
- [ ] Input Validation.
- [ ] Authentication.
- [ ] Authorization.
- [ ] Audit Log.
- [ ] Rate Limiting.
- [ ] Task Correlation ID.
- [ ] Chống gọi lặp.
- [ ] Kiểm tra dữ liệu đầu vào.

Mặc định chỉ lắng nghe localhost.


## TASK-503: Kết nối hai chiều

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-502 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Tiên Linh gọi MCP bên ngoài.
- [ ] Codex gọi MCP của Tiên Linh.
- [ ] Claude Code gọi MCP của Tiên Linh.
- [ ] Antigravity gọi MCP nếu được hỗ trợ.
- [ ] n8n gọi MCP nếu được hỗ trợ.
- [ ] Kết nối ChatGPT từ xa nếu có phương thức chính thức phù hợp.
- [ ] Xác thực kết nối từ xa.
- [ ] Thông báo nhiệm vụ qua nhân vật.
- [ ] Theo dõi vòng đời nhiệm vụ.


## TASK-504: Quản lý quyền

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-503 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Quyền theo Agent.
- [ ] Quyền theo dự án.
- [ ] Quyền theo MCP Server.
- [ ] Quyền theo tool.
- [ ] Quyền đọc file.
- [ ] Quyền chỉnh sửa file.
- [ ] Quyền chạy build.
- [ ] Quyền chạy test.
- [ ] Quyền truy cập mạng.
- [ ] Quyền gọi workflow.
- [ ] Quyền gửi dữ liệu ra ngoài.
- [ ] Quyền thực thi tự động.
- [ ] Thu hồi quyền.
- [ ] Nhật ký cấp quyền.

Hỗ trợ cấp quyền một lần theo phạm vi dự án để hạn chế xác nhận lặp lại.

Không vượt qua sandbox hoặc cơ chế bảo mật của Agent bên ngoài.

### Nghiệm thu giai đoạn 5

Tiên Linh có thể gọi MCP Server thực tế và các Agent bên ngoài có thể gọi công cụ MCP của Tiên Linh trong phạm vi được cấp quyền.

---

# IX. GIAI ĐOẠN 6 — GIỌNG NÓI, LINH THÚ VÀ MỞ RỘNG


## TASK-601: Voice Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-504 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Text-to-Speech.
- [ ] Speech-to-Text.
- [ ] Tiếng Việt.
- [ ] Giọng nữ.
- [ ] Chọn giọng.
- [ ] Điều chỉnh tốc độ.
- [ ] Điều chỉnh âm lượng.
- [ ] Push-to-talk.
- [ ] Tích hợp giọng nói local.
- [ ] Tích hợp nhà cung cấp giọng nói bên ngoài.
- [ ] Hoạt ảnh miệng khi nói.
- [ ] Quản lý quyền microphone.


## TASK-602: Linh thú

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-601 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Hệ thống quản lý linh thú.
- [ ] Tiểu hồ ly.
- [ ] Linh miêu.
- [ ] Tiểu phượng hoàng.
- [ ] Tiểu linh long.
- [ ] Linh thú đi theo tiên tử.
- [ ] Linh thú tương tác icon.
- [ ] Linh thú tương tác với tiên tử.
- [ ] Mở khóa theo cảnh giới.
- [ ] Tùy chỉnh số linh thú xuất hiện.
- [ ] Không tính trùng thời gian tu luyện.


## TASK-603: Personality Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-602 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Tính cách dịu dàng.
- [ ] Tính cách tinh nghịch.
- [ ] Tính cách lạnh lùng.
- [ ] Tính cách vui vẻ.
- [ ] Lời thoại theo thời gian.
- [ ] Lời thoại theo hành vi.
- [ ] Lời thoại theo cảnh giới.
- [ ] Lời thoại khi hoàn thành nhiệm vụ.
- [ ] Tùy chỉnh cách xưng hô.
- [ ] Tùy chỉnh tần suất trò chuyện.
- [ ] Hệ thống độ thân mật.

Độ thân mật không ảnh hưởng tốc độ tích lũy tu vi cơ bản.


## TASK-604: Memory Engine

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-603 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Lưu thông tin người dùng cho phép.
- [ ] Lưu sở thích.
- [ ] Lưu thông tin dự án.
- [ ] Lưu ngữ cảnh công việc.
- [ ] Tìm kiếm trí nhớ.
- [ ] Sửa trí nhớ.
- [ ] Xóa trí nhớ.
- [ ] Bật/tắt trí nhớ.
- [ ] Giới hạn context gửi đến AI.
- [ ] Bảo vệ dữ liệu cá nhân.


## TASK-605: Plugin System

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-604 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Plugin Manifest.
- [ ] Plugin Loader.
- [ ] Plugin Versioning.
- [ ] Kiểm tra tương thích.
- [ ] Plugin AI Provider.
- [ ] Plugin Agent.
- [ ] Plugin nhân vật.
- [ ] Plugin trang phục.
- [ ] Plugin hoạt ảnh.
- [ ] Plugin pháp bảo.
- [ ] Plugin linh thú.
- [ ] Plugin công cụ.
- [ ] Bật/tắt plugin.
- [ ] Gỡ plugin.
- [ ] Kiểm soát quyền plugin.

---

# X. GIAI ĐOẠN 7 — HOÀN THIỆN SẢN PHẨM


## TASK-701: Giao diện cài đặt

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-605 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Cài đặt chung.
- [ ] Cài đặt nhân vật.
- [ ] Cài đặt hoạt ảnh.
- [ ] Cài đặt tu luyện.
- [ ] Cài đặt AI.
- [ ] Cài đặt Agent.
- [ ] Cài đặt MCP.
- [ ] Cài đặt dự án.
- [ ] Cài đặt giọng nói.
- [ ] Cài đặt bảo mật.
- [ ] Cài đặt phím tắt.
- [ ] Cài đặt thông báo.
- [ ] Cài đặt hiệu năng.
- [ ] Light Mode.
- [ ] Dark Mode.


## TASK-702: Backup và Restore

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-701 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Sao lưu SQLite.
- [ ] Sao lưu cấu hình.
- [ ] Sao lưu tiến trình tu luyện.
- [ ] Sao lưu lịch sử chat.
- [ ] Sao lưu nhiệm vụ.
- [ ] Sao lưu danh sách dự án.
- [ ] Khôi phục dữ liệu.
- [ ] Migration dữ liệu.
- [ ] Xuất/nhập cấu hình.
- [ ] Không xuất API Key dạng văn bản thuần mặc định.


## TASK-703: Tối ưu hiệu năng

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-702 | TESTING | docs/FlightRibbon-Smooth.md, scripts/SmoothCheck | Release x64 đạt | 34/34, 3 EXE và 2 Preview đạt | e96cdab | Cần thử dài hạn và GPU

Mục tiêu thiết kế:

| Chỉ số | Mục tiêu |
|---|---|
| CPU khi nghỉ | Dưới 1% nếu khả thi |
| RAM Desktop Pet | 50–150 MB |
| FPS | 30–60 |
| Internet | Không bắt buộc |
| Chạy nền | Ổn định |
| Nhiều màn hình | Có |
| DPI Scaling | Có |

Công việc:

- [ ] CPU Profiling.
- [ ] Memory Profiling.
- [ ] Animation Profiling.
- [ ] Kiểm tra memory leak.
- [ ] Tối ưu polling.
- [ ] Tối ưu tài nguyên ảnh.
- [ ] Tối ưu SQLite.
- [ ] Tối ưu log.
- [ ] Giảm FPS khi nghỉ.
- [ ] Tạm dừng hiệu ứng không cần thiết.
- [ ] Chế độ tiết kiệm tài nguyên.
- [ ] Đo hiệu năng thực tế.


## TASK-704: Kiểm thử Windows

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-703 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Windows 10.
- [ ] Windows 11.
- [ ] Một màn hình.
- [ ] Nhiều màn hình.
- [ ] DPI khác nhau.
- [ ] Thay đổi độ phân giải.
- [ ] Taskbar tự ẩn.
- [ ] Khóa màn hình.
- [ ] Sleep.
- [ ] Hibernate.
- [ ] Tắt màn hình.
- [ ] Khởi động lại.
- [ ] Chơi game toàn màn hình.
- [ ] Mất Internet.
- [ ] Mất kết nối AI.
- [ ] API lỗi 429.
- [ ] Agent bị gián đoạn.
- [ ] MCP Server mất kết nối.
- [ ] Crash ứng dụng.
- [ ] Khôi phục dữ liệu.


## TASK-705: Kiểm thử bảo mật

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-704 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Không lộ API Key.
- [ ] Không lộ thông tin xác thực.
- [ ] Không ghi bí mật vào log.
- [ ] Kiểm tra quyền Agent.
- [ ] Kiểm tra quyền MCP.
- [ ] Kiểm tra truy cập ngoài workspace.
- [ ] Kiểm tra dữ liệu đầu vào.
- [ ] Kiểm tra command injection.
- [ ] Kiểm tra prompt injection từ dữ liệu bên ngoài.
- [ ] Kiểm tra plugin không đáng tin cậy.
- [ ] Kiểm tra kết nối từ xa.
- [ ] Kiểm tra giới hạn ngân sách.
- [ ] Kiểm tra vòng lặp giao việc.


## TASK-706: Đóng gói

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-705 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Build Release.
- [ ] Publish Self-contained.
- [ ] EXE Portable.
- [ ] Windows Installer.
- [ ] Icon ứng dụng.
- [ ] Shortcut Desktop.
- [ ] Start Menu.
- [ ] Tùy chọn khởi động cùng Windows.
- [ ] Uninstaller.
- [ ] Giữ dữ liệu khi nâng cấp.
- [ ] Kiểm tra cài đặt trên máy Windows sạch.
- [ ] Tạo checksum bản phát hành.


## TASK-707: Tài liệu sử dụng

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-706 | TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước

- [ ] Hướng dẫn cài đặt.
- [ ] Hướng dẫn sử dụng nhân vật.
- [ ] Hướng dẫn tu luyện.
- [ ] Hướng dẫn thay trang phục.
- [ ] Hướng dẫn thêm API AI.
- [ ] Hướng dẫn kết nối Codex.
- [ ] Hướng dẫn kết nối Antigravity.
- [ ] Hướng dẫn kết nối Claude Code.
- [ ] Hướng dẫn kết nối n8n.
- [ ] Hướng dẫn cấu hình MCP.
- [ ] Hướng dẫn thêm plugin.
- [ ] Hướng dẫn backup.
- [ ] Hướng dẫn xử lý lỗi.
- [ ] Hướng dẫn build mã nguồn.

---




---

# XIV. GIAI ĐOẠN TIÊN CẢNH TƯƠNG TÁC (INTERACTIVE IMMORTAL WORLD)

**Mục tiêu:** Biến Windows Desktop thành thế giới tu tiên thu nhỏ nơi Tiểu Thanh Y sinh sống, di chuyển, tu luyện và tương tác với cảnh vật nhiều lớp.

## TASK-801: Giai đoạn 1 — Wallpaper Engine & Cầu nối đồng bộ

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | 5c1d2e9 | DONE | src/Core/WallpaperEngine.cs, src/Core/WallpaperSyncBridge.cs, src/Desktop/LivelyWallpaperAdapter.cs, src/Desktop/WallpaperWindow.cs | Release 0 warning, 0 error | 91/91 xUnit + SmokeExit=0 | đang commit | Kiểm thử live Lively pause/resume/restore thực tế trên Desktop khi có scene Giai đoạn 2

- [x] Khảo sát mã nguồn & kiểm chứng Lively Wallpaper 2.2.1.0 (GPL-3.0, CLI `setwp`/`closewp`/`app --play`, `WallpaperLayout.json`).
- [x] Thiết kế interface `IWallpaperEngine` độc lập engine.
- [x] Xây dựng `LivelyWallpaperAdapter` điều khiển Lively ngoài tiến trình (MP4, WebM, GIF, HTML/Canvas, đa màn hình, tỷ lệ/layout, ẩn GUI Lively).
- [x] Lưu snapshot và khôi phục hình nền Windows gốc (Win32 `SystemParametersInfo`) + `WallpaperLayout.json` khi tắt tính năng hoặc thoát app.
- [x] Tự động tạm dừng khi chơi game / ứng dụng toàn màn hình, khóa màn hình, ngủ, hoặc Desktop bị che khuất.
- [x] Xây dựng `WallpaperSyncBridge` (localhost WebSocket `127.0.0.1` có token xác thực theo phiên, tự kết nối lại).
- [x] Cho phép nhập hình nền cá nhân (MP4, WebM, GIF, HTML) và cấu hình tự khởi động cùng TienLinhAI.
- [x] Viết unit test cho adapter, khôi phục trạng thái, phân giải đường dẫn/lệnh và sync bridge.

## TASK-802: Giai đoạn 2 — Tiên cảnh mẫu Thanh Vân Tiên Đảo

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-801 | DONE | assets/scenes/thanh-van-tien-dao, src/Core/SceneModels.cs, src/Core/SceneManager.cs, docs/SCENE_ART_ASSET_LIST.md | Release 0 warning, 0 error | 94/94 xUnit đạt | đang commit | Kiểm thử hiển thị live qua Lively + nâng cấp lớp tranh vẽ tay nếu có

- [x] Xây dựng cấu trúc `scene.json` chuẩn hóa tọa độ `0..1` (walking polygon, paths, meditation, sleep, sit, read, sword flight, spell zones, icon-safe zones).
- [x] Tạo tiên cảnh HTML/Canvas nhiều lớp (Background, Midground, Terrain, Foreground, CloudLayer, WaterLayer, ParticleLayer, LightingLayer, EnvironmentVFX).
- [x] Hiệu ứng mây trôi, thác nước, cánh hoa đào rơi, linh khí lơ lửng, ánh sáng ngày/đêm mượt mà (camera đứng yên).
- [x] Lập danh sách tài nguyên đồ họa chất lượng cao cần bổ sung nếu thiếu.

## TASK-803: Giai đoạn 3 — Đồng bộ nhân vật & Điều hướng

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-802 | DONE | src/Core/SceneEventBus.cs, src/Core/SceneNavigationEngine.cs, src/Core/SceneSyncEngine.cs, src/Desktop/Program.cs | Release 0 warning, 0 error | 99/99 xUnit đạt | đang commit | Kiểm thử live chuyển cảnh/DPI với Lively chạy thực tế

- [x] Xây dựng `SceneManager`, `SceneEventBus`, `SceneSyncEngine` (đồng hồ đơn điệu thống nhất).
- [x] Xây dựng `SceneNavigationEngine` (đi bộ/chạy trên địa hình, bay ngự kiếm theo quỹ đạo giữa các đảo, tìm điểm đả tọa/ngủ/đọc sách/ngồi).
- [x] Hỗ trợ chuyển đổi giữa chế độ Tiên Cảnh và Desktop tự do khi kéo nhân vật ra ngoài vùng tương tác.
- [x] Hỗ trợ tính lại tọa độ khi đổi độ phân giải / DPI / màn hình.

## TASK-804: Giai đoạn 4 — Pháp thuật, Đột phá & Combo Studio

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-803 | DONE | src/Core/ComboStudioIntegration.cs, src/Core/ActionRegistry.cs, src/Desktop/EnvironmentVfxEngine.cs, src/Desktop/ComboStudioWindow.cs, assets/scenes/thanh-van-tien-dao/scene.js | Release 0 warning, 0 error | 103/103 xUnit đạt | đang commit | Kiểm thử live hiệu ứng tuyệt kỹ & đột phá trên Lively

- [x] Đồng bộ tuyệt kỹ (`WanJian`, `ZiXiao`, `FaXiang`, `IceLotus`, `PurpleLotus`) với môi trường tiên cảnh.
- [x] Đồng bộ hiệu ứng đột phá cảnh giới (mây kiếp, pháp trận, thiên lôi, sóng linh lực) và trả về trạng thái bình thường khi kết thúc.
- [x] Nâng cấp Combo Studio với Timeline Editor, cấu hình phạm vi/thời gian/số kiếm/tốc độ/màu sắc/môi trường/âm thanh và điều kiện tự chạy.
- [x] Kiểm tra an toàn cấu hình combo nhập từ ngoài.

## TASK-805: Giai đoạn 5 — Mở rộng 4 Tiên Cảnh & Scene Editor

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-804 | DONE | assets/scenes/*, src/Core/EnvironmentEngines.cs, src/Desktop/SceneEditorWindow.cs, src/Desktop/WallpaperWindow.cs | Release 0 warning, 0 error | 109/109 xUnit đạt | đang commit | Kiểm thử live hiển thị 4 cảnh mới trên Lively

- [x] Liên Hoa Linh Trì (hồ sen, cá linh, hội tụ linh khí, phản ứng Băng Liên/Tử Liên).
- [x] Trúc Lâm Tĩnh Viện (rừng trúc, suối nhỏ, ưu tiên chế độ tập trung).
- [x] Nguyệt Cung Tiên Cảnh (trăng lớn, sao trời, cung điện trên mây, giữ nguyên sprite ngủ).
- [x] Thiên Kiếp Linh Sơn (đỉnh núi tu luyện, mây kiếp, pháp trận cổ).
- [x] Giao diện Quản lý Tiên Cảnh (thư viện, thời tiết, ngày/đêm, đồng bộ style tím/vàng cổ phong).
- [x] Scene Editor trực quan (vẽ polygon, đặt điểm tương tác, đường bay, xuất/nhập tiên cảnh).

## TASK-806: Giai đoạn 6 — Tối ưu hiệu năng & Đóng gói Windows

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P1 | TASK-805 | DONE | src/Core/PerformanceManager.cs, src/Core/SceneAssetManager.cs, scripts/package-immortal-world.ps1, THIRD_PARTY_NOTICES.md, dist/ImmortalWorld | Release & Publish win-x64 đạt (`3A1857E4...`) | 112/112 xUnit + PublishedSmokeExit=0 | đang commit | Kiểm thử chạy dài nhiều giờ thực tế, Win10/11 đa màn hình thực tế & quay video minh chứng

- [x] Xây dựng `PerformanceManager` (Tiết kiệm, Cân bằng, Chất lượng cao, Trình diễn, Tự động; giới hạn 15/30/60 FPS).
- [x] Tối ưu tài nguyên & `SceneAssetManager` (giải phóng tài nguyên khi đổi cảnh, kiểm tra dung lượng tài nguyên).
- [x] Đóng gói `win-x64` tự chứa (`dist/ImmortalWorld/TienLinhAI.exe`, `Install-Startup.cmd`, `Uninstall-Cleanup.cmd`, `SHA256.txt`) & kiểm thử khói trên EXE đã publish.
- [x] Cập nhật tài liệu bản quyền/giấy phép (`THIRD_PARTY_NOTICES.md`, GPL-3.0).

---

# V. HỆ THỐNG ÂM THANH TIÊN LINH AI

## TASK-901: Tích hợp hệ thống âm thanh Tiên Linh AI (31 âm thanh nguyên bản)

Ưu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại
---|---|---|---|---|---|---|---
P0 | TASK-806 | DONE | assets/audio, src/Core/AudioOptions.cs, src/Core/AudioManifest.cs, src/Core/AudioSceneMapper.cs, src/Core/Progress.cs, src/Desktop/AudioManager.cs, src/Desktop/Desktop.csproj, src/Desktop/ImmortalTheme.cs, src/Desktop/ImmortalMenu.cs, src/Desktop/Profile.cs, src/Desktop/Program.cs, src/Desktop/ComboStudioWindow.cs, tests/AudioTests.cs | Release 0 warning, 0 error | 172/172 xUnit đạt | đang commit | Smoke `--smoke` gặp lỗi sẵn có tại `VfxCheck.cs` (`Magic render` timeout)

- [x] Giải nén `TienLinhAI-SoundPack-v1.0.zip` và `TienLinhAI-SkillSoundPack-v1.0.zip` vào `assets/audio/`.
- [x] Đọc `manifest.json` và `skills_manifest.json` qua `AudioManifest` (WAV cho UI/tu luyện/chiêu thức, OGG cho nhạc nền).
- [x] Xây dựng `AudioManager` dùng `NAudio` + `NAudio.Vorbis` chạy offline, preload hiệu ứng thường dùng, giới hạn hover (180ms) và polyphony (tối đa 6 voice).
- [x] Tích hợp âm thanh tương tác UI (`startup`, `click`, `hover`, `open_panel`, `close_panel`, `notification`, `success`, `error`).
- [x] Tích hợp âm thanh tu luyện và chiêu thức đồng bộ animation (`cultivation_start`, `cultivation_end`, `breakthrough`, `level_up`, `achievement`, `lotus_bloom`, `spirit_collect`, `sword_fly`, `ten_thousand_swords`, `heavenly_thunder`, `lotus_shield`, `sword_qi`, và chọn 10 chiêu thức trong Combo Studio).
- [x] Tích hợp nhạc nền thông minh chuyển theo tiên cảnh với crossfade 1.5 giây (`lotus_pond`, `mountain_sanctuary`, `celestial_palace`, `night_cultivation`, `immortal_cave`).
- [x] Bổ sung tab **Âm thanh** trong Hồ sơ & Cài đặt (bật/tắt, âm lượng tổng/từng nhóm, nút nghe thử, lưu vào SQLite).
- [x] Kiểm thử 172/172 xUnit (bao gồm giải mã toàn bộ 26 WAV và 5 OGG) và build Release 0 warning, 0 error.
 
- GEAR-04 | P2 | Phụ thuộc SpritePack, Store | TESTING | Bốn màu tiên y và bốn pháp bảo nổi trong Profile, CharacterRenderer, Regalia, Wardrobe, Store và manifest. Release đạt, 6 kiểm thử chọn lọc đạt gồm WardrobeTests. Chưa thử trực tiếp giao diện đang chạy. Commit tra theo GEAR-04.

- SPELL-05 | P2 | SpellEngine, SpellPack, ActionRegistry, AudioSceneMapper, Profile, Program, AnimationPreview, spells.json, SpellTests | TESTING | 5 tuyệt kỹ từ Luyện Khí. Release đạt, 60 kiểm thử chọn lọc đạt trên thư mục làm việc. Chưa kiểm tra trên bản cài. Tra commit theo SPELL-05.

- SPELL-V2 | P2 | SPELL-05 | SpellArts, SpellPack, spells.json, arts-v2.png | Release, 48 tests, preview and installed asset render passed. Check manual casts separately. Commit SPELL-V2.
 
- SPELL-BLEND | P2 | SPELL-V2 | SpellArts, SpellEngine, CharacterRenderer, SpellPack | Release OK, 196 tests passed on 1.0.2 with changes. Rendered five previews. Desktop review pending. Commit SPELL-BLEND.

- LIU-13 | P2 | LiuHuo | SpellArts, SpellPack, spells.json, liu13 textures, SpellTests | Release OK, 50 targeted tests passed, installed asset render and saved progress checked. Commit LIU-13.
- SYNC-14 | P2 | Thanh Y | Shared gesture and VFX timing for eight spells in desktop and preview. Release built, 199 tests passed, 64 render checks using installed assets, backup and post-update checkpoint verified. Commit SYNC-14.
- LIAN-28 | P2 | SYNC-14 | Liên Hoa Hồi Xuân V2.8 approved art, 132 transparent frames per layer at 24 FPS, exact 2250 ms release, desktop and preview, external asset packaging. 205 tests passed, Release build and six WPF renders verified, installed checkpoint matched. DONE.
- LIU-15 | P2 | SYNC-14, LIU-13 | Approved V15 flight and layered surrounding flames. 60 FPS flight and impact art, 50 FPS aura, continuously evaluated 45-degree accelerating path; first impact 1920 ms. 210 tests passed, seven WPF renders and drawing update check, Release and installed data verified. DONE.
- PKG-104 | P2 | LIU-15, LIAN-28 | Version 1.0.4 for the latest spell and audio assets; derive installer display and registry version from assembly metadata. 210 tests passed; installer Release build succeeded.
- GITHUB-MIGRATION | P2 | PKG-104 | Point the application update checker to tuannd051090-commits/-TienLinhAI. 211 tests passed including the new release URL.
- SPELL-CLARITY | P2 | LIU-15, LIAN-28, SYNC-14 | Improve alpha, contrast and color definition across eight spells while preserving timings and source artwork. Approved WPF comparison; 213 automated tests passed.
- MAGIC-BRIGHTNESS | P1 | SPELL-CLARITY | Preserve chosen spell brightness in quiet/low-quality modes, including ordinary casting and hand-seal VFX; grade magical art and protect the portrait from bright front overlays. Reproduced on Liên Hoa Linh Trì; 219 tests passed.
- BING-23 | P2 | MAGIC-BRIGHTNESS, SYNC-14 | DONE | Băng Tinh Trận V2.3: approved translucent ice sprites, cold mist, snow, 15 accelerating horizontal projectiles across 3 volleys, 1840 ms first release, mirrored rendering and reduced particles. Files: BingJing23, SpellPack, SpellEngine, spells.json, bingjing-v23, SpellTests. Release and publish passed, 220/220 tests, WPF and installed assets verified, data backup and checkpoint comparison passed. Preview smoke passed; ordinary Magic render smoke failed on both old and new EXE. Commit BING-23.
- BING-24 | P1 | BING-23 | DONE | Fix dropped/overlapping ice volleys and drawing stalls. Auto-face available screen space, preview fit, 5400 ms duration, three separated release times, pre-painted flight trails and single-texture animated mist. Release and publish passed; 220/220 tests; 324 drawing updates in 613 ms, three volley render captures, installed data verified. Commit BING-24.
- SPELL-TRIPLE | P2 | BING-24, LIU-15, SYNC-14 | DONE | Three independently timed Vạn Kiếm, Liệt Hỏa and Tử Tiêu volleys with original art, repeated cast pulses, sound cues, preview fit, reduced-motion support, and config/action durations 7500/6900/5900 ms. Updated SpellTiming, SpellEngine, SpellArts, LiuHuo15Frames, Program, AnimationPreview, ActionRegistry, spells.json, spell-engine.js and tests. Release and publish passed, 225/225 full tests and 46/46 final targeted tests, nine WPF wave captures, installed data verified. Commit SPELL-TRIPLE.
- SPELL-CD | P1 | SPELL-TRIPLE | DONE | Independent per-spell 20-second cooldown from cast start, shared eligibility for manual/auto/combo, ordered combo retry for a cooling skill, and live menu countdown/enable status. Files: SpellCooldowns, Program, Profile, ImmortalMenu, SpellTests. Release and publish passed; 226/226 full tests, final focused cooldown test and live submenu verification passed. Installed checkpoint verified. Commit SPELL-CD.
- SPELL-RUNTIME | P1 | SPELL-TRIPLE, SPELL-CD, BING-24 | DONE | Clamp animation clock across render stalls and synchronize actor, spell overlays, scene timing and wave sounds; stable per-layer viewports, 24 fps software cap, reusable animated snow layers. Files: SpellPlaybackClock, SpellViewport, Program, VfxOverlay, SpellEngine, PerformanceManager, BingJing23, six snow PNGs and regression tests. Release and publish passed; 229/229 tests; 8/8 live casts including exact wave counts. BingJing longest observed tick gap 375 ms before vs 110 ms after. 4/4 attack casts retained all 3 waves during injected 375 ms dispatcher stalls with installed assets. Updated installed checkpoint verified. Commit SPELL-RUNTIME.
- SPELL-QUIET | P1 | SPELL-RUNTIME, BING-24, SPELL-TRIPLE | DONE | Fix missing fireballs (quiet/reduced previously 3 instead of 7), retain all primary sword counts, decouple quiet from spell visuals, pre-composite both ice ambient layers at 24fps and maintain independent projectile positions. Fractional render pacing with 30fps software cast cap when budget permits. 231/231 full tests and 4/4 final focused tests; live quiet/forced-reduced 216px tests from updated portable assets verified 5/5/5 ice spears and 7/7/7 fireballs; BingJing 158 ticks in 5.453s, max gap 94ms. Installed and active portable EXE updated, checkpoint verified. Commit SPELL-QUIET.

- WANJIAN-25C | P2 | SPELL-TRIPLE, SPELL-QUIET | DONE | Approved three-stream, nine-target V2.5C; retains original summon and three releases. Files: SpellEngine, SpellViewport, AnimationPreview, ActionRegistry, spells.json, spell-engine.js, SpellTests. Release and publish passed; 231/231 tests, 8/8 live casts, isolated sword tests pass in both profiles; installed and portable files updated, checkpoint verified. Commit WANJIAN-25C.

- PKG-105 | P2 | WANJIAN-25C, SPELL-QUIET | DONE | Version 1.0.5, self-contained installer with all current spell, scene, character and audio assets. Publish passed and all 263 source runtime assets verified against package and Git. Commit PKG-105.

- SPELL-105-SMOOTH | P1 | PKG-105, WANJIAN-25C | DONE | Keep nine sword targets on the active display when forward space is constrained, retain full 24 fps baked lotus, reuse frozen spark geometry. Release build and publish passed; 233/233 automated tests, 16/16 live tests (normal/reduced), 4/4 injected stall tests with full volleys, 132/132 rear lotus frames observed in both profiles. Installed EXE and checkpoint verified. Commit SPELL-105-SMOOTH.

- DESKTOP-105-STABLE | P1 | SPELL-105-SMOOTH | DONE | Match production spell pacing to verified 30 fps, temporarily pause the animated wallpaper for quiet casts and resume it at cast end; optimize localized aura in all five scenes. Files: PerformanceManager, Program, scene.js, PerformanceAndAssetTests. Release and installer publish passed; 233/233 tests, five scene JavaScript pacing checks, 8/8 live casts with active Liên Hoa Linh Trì and actual 60 fps setting; max gap 78 ms, required counts retained and wallpaper pause/resume verified. Commit DESKTOP-105-STABLE.

- PKG-106 | P2 | DESKTOP-105-STABLE | DONE | Version 1.0.6, publish full self-contained installer, verify 263 tracked runtime assets and 275 embedded payload hashes. Read-only cultivation checkpoint snapshot backup unchanged after extraction; locked checkpoint and overlapping installation path rejected. 30/30 final targeted tests, prior 233/233 optimized-build tests and 8/8 live casts passed. Commit PKG-106.

- LIU-16 | P2 | LIU-15, DESKTOP-105-STABLE | DONE | Three independent hand releases aligned to the existing meteor launches (840/2640/4440 ms), reused aura animation per wave, directional fire energy and rotating original fire ground seal. Files: SpellTiming, LiuHuo15Frames, SpellEngine, SpellViewport, Program, spells.json, fire-ground-seal.png, tests. 234/234 tests; two Windows runtime casts passed exact release and 7/7/7 effect counts; installed checkpoint verified. Commit LIU-16.

- LIU-161 | P2 | LIU-16 | DONE | Replace hand force streaks with a single expanding circular fire shockwave at each release. Original transparent ring texture; preserve V16 ground seal and flight timing. Files: SpellEngine, spells.json, fire-hand-shockwave.png, LiuHuo15Tests. 235/235 tests; normal and quiet wallpaper live tests verify three hand waves and all 7/7/7 fireballs, installed checkpoint verified. Commit LIU-161.

- LIU-162 | P2 | LIU-161 | DONE | One initial seal followed by three palm thrusts with open-hand recovery; continuous fire aura between releases. Files: SpellTiming, LiuHuo15Frames, SpellTimingTests, LiuHuo15Tests. 237/237 tests, two live tests verify three distinct thrusts and no repeated seal, preserved projectile counts and installed checkpoint. Commit LIU-162.

- PKG-107 | P2 | LIU-162, PKG-106 | DONE | Release 1.0.7 approved V16.2, self-contained installer, 265 source assets and 277 embedded files verified. Backup snapshot hash and integrity unchanged after extraction, locked checkpoint and overlapping install path rejected. 35/35 final targeted tests, prior 237/237 tests and both live casts passed. Commit PKG-107.
