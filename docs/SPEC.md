# DỰ ÁN TIÊN LINH AI DESKTOP

**Tên tiếng Anh:** Tien Linh AI Desktop  
**Nhân vật mặc định:** Tiểu Thanh Y  
**Nền tảng:** Windows 10/11  
**Loại sản phẩm:** Desktop Pet + Cultivation Game + AI Assistant + Multi-Agent Hub  
**Ngôn ngữ mặc định:** Tiếng Việt  
**Hình thức phát hành:** EXE Portable và Windows Installer

---

# I. MỤC TIÊU SẢN PHẨM

Xây dựng một ứng dụng nhân vật Chibi tiên tử sống trên màn hình máy tính, có khả năng:

- Tự di chuyển và tương tác với môi trường Windows.
- Tương tác với icon, cửa sổ, Taskbar và con trỏ chuột.
- Có hoạt ảnh, biểu cảm và tính cách riêng.
- Tu luyện và thăng cấp dựa trên thời gian thực tế xuất hiện trên màn hình.
- Mở khóa trang phục, pháp bảo, pháp thuật và linh thú.
- Hỏi đáp nhanh thông qua nhiều nhà cung cấp AI.
- Giao nhiệm vụ trực tiếp cho Codex, Antigravity, Claude Code và n8n.
- Kết nối MCP Server và cung cấp MCP Server riêng.
- Điều phối nhiều AI Agent cùng thực hiện công việc.
- Hoạt động offline đối với toàn bộ tính năng nhân vật và tu luyện.

Ứng dụng không bắt buộc sử dụng VPS, backend đám mây hoặc tài khoản AI trả phí.

---

# II. CÔNG NGHỆ VÀ KIẾN TRÚC

## 1. Công nghệ chính

| Thành phần | Công nghệ |
|---|---|
| Ngôn ngữ | C# |
| Framework | .NET 10 LTS hoặc LTS phù hợp |
| Desktop UI | WPF |
| Kiến trúc UI | MVVM |
| Windows Integration | Win32 API, UI Automation |
| Hoạt ảnh | Sprite Animation, Skeletal Animation |
| Hiệu ứng | Particle System |
| Hành vi | State Machine, Behavior Tree |
| Cơ sở dữ liệu | SQLite |
| Cấu hình | JSON |
| Bảo mật API Key | Windows DPAPI |
| AI Integration | HTTP API, Streaming |
| Agent Integration | CLI, SDK, HTTP |
| MCP | MCP SDK |
| Kiểm thử | xUnit |
| Quản lý mã nguồn | Git |
| Đóng gói | Self-contained EXE, Installer |

## 2. Nguyên tắc kiến trúc

- Local-first.
- Module hóa.
- Không phụ thuộc cố định vào một nhà cung cấp AI.
- Không hardcode API Key.
- Không gọi AI để quyết định các hành vi đơn giản của nhân vật.
- Không yêu cầu Internet cho hệ thống tu luyện.
- Các module có thể bật hoặc tắt độc lập.
- Tích hợp Agent thông qua adapter.
- Tài nguyên nhân vật được quản lý độc lập với mã nguồn.
- Ưu tiên hiệu năng, khả năng bảo trì và mở rộng.

---

# III. GIAI ĐOẠN 0 — KHỞI TẠO DỰ ÁN

## TASK-000: Kiểm tra môi trường

- [ ] Kiểm tra phiên bản Windows.
- [ ] Kiểm tra .NET SDK.
- [ ] Kiểm tra Git.
- [ ] Kiểm tra công cụ build.
- [ ] Kiểm tra khả năng chạy WPF.
- [ ] Kiểm tra các AI CLI hiện có.
- [ ] Xác định thư mục dự án.
- [ ] Không thay đổi các dự án khác trên máy tính.

## TASK-001: Khởi tạo mã nguồn

- [ ] Tạo Git repository riêng.
- [ ] Tạo .NET Solution.
- [ ] Khởi tạo các project.
- [ ] Thiết lập Dependency Injection.
- [ ] Thiết lập MVVM.
- [ ] Thiết lập Structured Logging.
- [ ] Thiết lập SQLite.
- [ ] Thiết lập hệ thống cấu hình.
- [ ] Thiết lập xử lý exception.
- [ ] Thiết lập unit test.
- [ ] Thiết lập integration test.

## TASK-002: Tạo tài liệu dự án

- [ ] README.md.
- [ ] AGENTS.md.
- [ ] ARCHITECTURE.md.
- [ ] ROADMAP.md.
- [ ] TASKS.md.
- [ ] CHANGELOG.md.
- [ ] SECURITY.md.
- [ ] TESTING.md.
- [ ] BUILD.md.

### Nghiệm thu giai đoạn 0

Solution build thành công, cấu trúc mã nguồn rõ ràng, có Git và hệ thống theo dõi công việc.

---

# IV. GIAI ĐOẠN 1 — DESKTOP PET ENGINE

**Mục tiêu:** Tiểu Thanh Y xuất hiện thực sự trên Desktop Windows và có thể tự hoạt động.

## TASK-101: Thiết kế nhân vật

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

- [ ] Tạo Character Manifest.
- [ ] Tạo cấu trúc quản lý Sprite.
- [ ] Tạo cấu trúc quản lý Animation.
- [ ] Tạo hệ thống layer trang phục.
- [ ] Tạo hệ thống layer tóc.
- [ ] Tạo hệ thống layer pháp bảo.
- [ ] Tạo hệ thống biểu cảm.
- [ ] Tạo điểm neo cho tay, chân và linh kiếm.
- [ ] Tạo tài nguyên placeholder có thể thay thế.
- [ ] Chuẩn hóa định dạng tài nguyên nhân vật.

Không sử dụng ảnh tĩnh di chuyển qua lại làm sản phẩm hoàn chỉnh.

## TASK-102: Cửa sổ Desktop Pet

- [ ] Cửa sổ không viền.
- [ ] Nền trong suốt.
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

- [ ] Animation Controller.
- [ ] Sprite Sheet Loader.
- [ ] Frame Scheduler.
- [ ] Animation Transition.
- [ ] Animation Loop.
- [ ] Animation Priority.
- [ ] Lật hướng nhân vật.
- [ ] Đồng bộ vị trí với hoạt ảnh.
- [ ] Hỗ trợ 30–60 FPS.
- [ ] Giảm FPS khi nghỉ.
- [ ] Kiểm tra tài nguyên thiếu hoặc lỗi.

## TASK-104: Desktop Interaction Engine

- [ ] Nhận diện vị trí icon Desktop.
- [ ] Đọc tên icon.
- [ ] Nhận diện kích thước icon.
- [ ] Nhận diện Taskbar.
- [ ] Nhận diện cửa sổ đang mở.
- [ ] Nhận diện cửa sổ đang hoạt động.
- [ ] Nhận diện mép cửa sổ.
- [ ] Nhận diện vị trí chuột.
- [ ] Nhận diện vùng màn hình khả dụng.
- [ ] Nhận diện ứng dụng toàn màn hình.
- [ ] Theo dõi thay đổi vị trí cửa sổ.
- [ ] Theo dõi thay đổi cấu hình màn hình.
- [ ] Xây dựng phương án dự phòng nếu không đọc được icon.

Ưu tiên Windows UI Automation và Win32 API.

Không tự ý xóa, di chuyển hoặc mở icon.

## TASK-105: Movement Engine

- [ ] Đi bộ trên Taskbar.
- [ ] Chạy giữa các icon.
- [ ] Nhảy từ icon này sang icon khác.
- [ ] Ngồi trên icon.
- [ ] Leo lên mép cửa sổ.
- [ ] Đi bộ trên mép cửa sổ.
- [ ] Ngồi đung đưa chân.
- [ ] Ngự kiếm phi hành.
- [ ] Tìm vị trí nghỉ ngơi.
- [ ] Tránh vượt khỏi màn hình.
- [ ] Chuyển giữa nhiều màn hình.
- [ ] Xử lý trọng lực và tiếp đất.
- [ ] Tìm đường đơn giản.
- [ ] Xử lý khi cửa sổ hoặc icon thay đổi vị trí.

## TASK-106: Behavior Engine

- [ ] Tự lựa chọn hành động.
- [ ] Tự đi dạo.
- [ ] Tự nghỉ ngơi.
- [ ] Tự đả tọa.
- [ ] Tự ngủ.
- [ ] Tự khám phá icon.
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

- [ ] Hiệu ứng linh khí.
- [ ] Hiệu ứng hoa sen.
- [ ] Hiệu ứng kiếm khí.
- [ ] Hiệu ứng ngự kiếm.
- [ ] Hiệu ứng trái tim.
- [ ] Hiệu ứng đám mây.
- [ ] Hiệu ứng ánh sáng.
- [ ] Hiệu ứng pháp trận.
- [ ] Hiệu ứng thiên lôi.
- [ ] Tùy chỉnh chất lượng hiệu ứng.

## TASK-108: System Tray

- [ ] Biểu tượng ứng dụng.
- [ ] Hiện/ẩn nhân vật.
- [ ] Tạm dừng hành vi.
- [ ] Chế độ yên tĩnh.
- [ ] Mở cài đặt.
- [ ] Mở hồ sơ nhân vật.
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

- [ ] Sử dụng monotonic clock.
- [ ] Theo dõi thời gian phiên hiện tại.
- [ ] Theo dõi thời gian trong ngày.
- [ ] Theo dõi tổng thời gian.
- [ ] Theo dõi trạng thái hiển thị.
- [ ] Theo dõi khóa/mở khóa Windows.
- [ ] Theo dõi màn hình bật/tắt.
- [ ] Theo dõi Sleep/Resume.
- [ ] Theo dõi Hibernate.
- [ ] Không tính trùng nhiều màn hình.
- [ ] Không tính trùng nhiều phiên ứng dụng.
- [ ] Chống sai lệch khi thay đổi giờ hệ thống.
- [ ] Không cộng thời gian offline.
- [ ] Tự động lưu mỗi 30 giây.
- [ ] Lưu khi trạng thái hiển thị thay đổi.
- [ ] Khôi phục checkpoint sau crash.
- [ ] Ghi rõ giới hạn kỹ thuật khi không thể xác minh tình trạng che khuất.

## TASK-202: Cultivation Engine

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

- [ ] Tính tu vi.
- [ ] Tính cảnh giới.
- [ ] Tính tầng hiện tại.
- [ ] Tính thời gian còn lại.
- [ ] Tự động tăng tầng.
- [ ] Tự động đột phá.
- [ ] Hỗ trợ vượt nhiều tầng.
- [ ] Quản lý lịch sử đột phá.
- [ ] Quản lý phần thưởng.
- [ ] Đọc cấu hình cảnh giới từ JSON.
- [ ] Hỗ trợ bổ sung cảnh giới mới.
- [ ] Tạo nguồn thời gian giả lập phục vụ kiểm thử.

## TASK-203: Breakthrough Engine

- [ ] Phát hiện đủ điều kiện đột phá.
- [ ] Tìm vị trí thích hợp.
- [ ] Hoạt ảnh đả tọa.
- [ ] Hiệu ứng hội tụ linh khí.
- [ ] Hiệu ứng pháp trận.
- [ ] Hiệu ứng thiên kiếp.
- [ ] Hiệu ứng đột phá.
- [ ] Hiển thị cảnh giới mới.
- [ ] Mở khóa phần thưởng.
- [ ] Lưu dữ liệu ngay lập tức.
- [ ] Hoãn hiệu ứng khi đang làm việc toàn màn hình.
- [ ] Không chiếm focus.

Đột phá tự động, không yêu cầu vật phẩm hoặc API AI.

## TASK-204: Trang phục

- [ ] Hệ thống Inventory.
- [ ] Trang phục mặc định.
- [ ] Trang phục theo cảnh giới.
- [ ] Hệ thống kiểu tóc.
- [ ] Trâm cài tóc.
- [ ] Phụ kiện.
- [ ] Dải lụa.
- [ ] Thay đổi màu sắc.
- [ ] Xem trước trang phục.
- [ ] Thay trang phục.
- [ ] Lưu bộ trang phục yêu thích.
- [ ] Nhập gói trang phục mới.

Trang phục phải giữ nguyên nhận diện nhân vật.

## TASK-205: Pháp bảo

- [ ] Linh kiếm cơ bản.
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

- [ ] Kiếm khí.
- [ ] Băng liên thuật.
- [ ] Hỏa liên thuật.
- [ ] Linh khí hộ thể.
- [ ] Triệu hồi mây.
- [ ] Dịch chuyển.
- [ ] Pháp trận.
- [ ] Hiệu ứng thiên lôi.
- [ ] Mở khóa pháp thuật theo cảnh giới.
- [ ] Điều chỉnh tần suất thi triển.

## TASK-207: Hồ sơ tu luyện

Giao diện hiển thị:

- [ ] Tên nhân vật.
- [ ] Ảnh đại diện.
- [ ] Cảnh giới.
- [ ] Tầng hiện tại.
- [ ] Tổng tu vi.
- [ ] Tổng giờ On-Screen.
- [ ] Thời gian hôm nay.
- [ ] Thời gian phiên hiện tại.
- [ ] Thanh tiến trình.
- [ ] Thời gian đến tầng tiếp theo.
- [ ] Thời gian đến cảnh giới tiếp theo.
- [ ] Phần thưởng tiếp theo.
- [ ] Lịch sử đột phá.
- [ ] Trang phục đã mở khóa.
- [ ] Pháp bảo đã mở khóa.
- [ ] Trạng thái bộ đếm.
- [ ] Nguyên nhân tạm dừng tính tu vi.

## TASK-208: Lưu dữ liệu tu luyện

- [ ] SQLite schema.
- [ ] Transaction.
- [ ] Checkpoint.
- [ ] Migration.
- [ ] Backup.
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

- [ ] Mở hỏi đáp nhanh.
- [ ] Chụp màn hình.
- [ ] Dịch văn bản.
- [ ] Phân tích clipboard.
- [ ] Ẩn/hiện nhân vật.
- [ ] Mở trung tâm giao việc.
- [ ] Tùy chỉnh phím tắt.
- [ ] Phát hiện xung đột phím tắt.

## TASK-307: AI Character Integration

- [ ] Hoạt ảnh suy nghĩ khi gửi câu hỏi.
- [ ] Hoạt ảnh trò chuyện khi streaming.
- [ ] Hoạt ảnh vui vẻ khi hoàn thành.
- [ ] Hoạt ảnh lỗi khi API thất bại.
- [ ] Lời thoại theo tính cách.
- [ ] Bong bóng hội thoại.
- [ ] Thông báo kết quả.
- [ ] Không làm gián đoạn hoạt ảnh Desktop.

## TASK-308: Token và chi phí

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

- [ ] Tích hợp OpenAI API.
- [ ] Phân biệt ChatGPT, OpenAI API và Codex.
- [ ] Hỗ trợ nhiệm vụ phân tích.
- [ ] Hỗ trợ nhiệm vụ lập kế hoạch.
- [ ] Hỗ trợ nghiên cứu nếu API cung cấp công cụ tương ứng.
- [ ] Hỗ trợ tổng hợp kết quả Agent.
- [ ] Nghiên cứu phương thức kết nối ChatGPT chính thức.
- [ ] Không giả định có thể gửi trực tiếp prompt vào cuộc trò chuyện ChatGPT đang mở.

## TASK-406: n8n Adapter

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

- [ ] Kiểm tra trạng thái Git.
- [ ] Tạo branch riêng.
- [ ] Tạo worktree riêng.
- [ ] Cô lập nhiệm vụ.
- [ ] Phát hiện xung đột.
- [ ] Hiển thị diff.
- [ ] Tổng hợp kết quả.
- [ ] Không tự merge hoặc push ngoài quyền đã cấp.

## TASK-412: Trung tâm giao việc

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

# XI. CẤU TRÚC MÃ NGUỒN

```text
TienLinhAI/
├── src/
│   ├── TienLinh.Desktop/
│   ├── TienLinh.Core/
│   ├── TienLinh.Character/
│   ├── TienLinh.Animation/
│   ├── TienLinh.Behavior/
│   ├── TienLinh.Physics/
│   ├── TienLinh.Windows/
│   ├── TienLinh.Effects/
│   ├── TienLinh.Cultivation/
│   ├── TienLinh.TimeTracking/
│   ├── TienLinh.Inventory/
│   ├── TienLinh.Progression/
│   ├── TienLinh.AI/
│   ├── TienLinh.Agents/
│   ├── TienLinh.Orchestrator/
│   ├── TienLinh.Tasks/
│   ├── TienLinh.Projects/
│   ├── TienLinh.MCP/
│   ├── TienLinh.Memory/
│   ├── TienLinh.Voice/
│   ├── TienLinh.Storage/
│   ├── TienLinh.Security/
│   └── TienLinh.Plugins/
├── assets/
│   ├── characters/
│   │   └── thanh-y/
│   │       ├── sprites/
│   │       ├── animations/
│   │       ├── expressions/
│   │       ├── costumes/
│   │       ├── artifacts/
│   │       ├── effects/
│   │       ├── voices/
│   │       └── manifest.json
│   ├── spirit-pets/
│   ├── icons/
│   └── themes/
├── config/
│   ├── cultivation.json
│   ├── realms.json
│   ├── rewards.json
│   ├── costumes.json
│   ├── artifacts.json
│   ├── animations.json
│   └── behaviors.json
├── tests/
├── docs/
├── scripts/
├── installer/
├── AGENTS.md
├── ARCHITECTURE.md
├── ROADMAP.md
├── TASKS.md
├── CHANGELOG.md
├── SECURITY.md
├── README.md
└── TienLinhAI.sln
```

Cấu trúc trên là định hướng module. Có thể sử dụng namespace hoặc thư mục thay cho project riêng nếu việc tách quá nhiều project gây phức tạp không cần thiết.

---

# XII. CÁC PHIÊN BẢN PHÁT HÀNH

| Phiên bản | Nội dung |
|---|---|
| V0.1 | Nhân vật xuất hiện trên Desktop |
| V0.2 | Hoạt ảnh và di chuyển |
| V0.3 | Tương tác icon, cửa sổ |
| V0.4 | On-Screen Time Tracker |
| V0.5 | Cảnh giới và đột phá |
| V0.6 | Trang phục, pháp bảo, pháp thuật |
| V0.7 | Hỏi đáp AI đa model |
| V0.8 | Codex Agent |
| V0.9 | Antigravity, Claude Code, n8n |
| V0.10 | Agent Orchestrator |
| V0.11 | MCP Client và Server |
| V0.12 | Giọng nói, linh thú, plugin |
| V1.0 | Sản phẩm hoàn chỉnh |

Mỗi phiên bản phải có khả năng build, chạy và kiểm thử độc lập.

---

# XIII. QUY TẮC LÀM VIỆC DÀNH CHO CODEX

Codex đóng vai trò kiến trúc sư phần mềm, lập trình viên Windows Desktop, kỹ sư AI Integration và kỹ sư kiểm thử.

## Quy trình thực hiện

1. Kiểm tra môi trường.
2. Đọc toàn bộ đặc tả.
3. Tạo tài liệu dự án.
4. Tạo TASKS.md chứa toàn bộ đầu việc.
5. Xác định quan hệ phụ thuộc giữa các nhiệm vụ.
6. Thực hiện theo thứ tự ưu tiên.
7. Build sau mỗi nhóm công việc.
8. Chạy kiểm thử.
9. Sửa lỗi.
10. Cập nhật trạng thái nhiệm vụ.
11. Commit Git.
12. Chuyển sang nhiệm vụ tiếp theo.

## Trạng thái quản lý công việc

- TODO: Chưa thực hiện.
- IN_PROGRESS: Đang thực hiện.
- BLOCKED: Có trở ngại.
- TESTING: Đang kiểm thử.
- DONE: Hoàn thành và đạt nghiệm thu.

Mỗi nhiệm vụ phải ghi:

- Task ID.
- Mô tả.
- Mức ưu tiên.
- Nhiệm vụ phụ thuộc.
- Trạng thái.
- File liên quan.
- Kết quả build.
- Kết quả test.
- Commit ID.
- Vấn đề còn tồn tại.

## Nguyên tắc thực thi

- Chủ động triển khai, không chỉ lập kế hoạch.
- Không hỏi lại những nội dung đã được đặc tả.
- Tự quyết định các chi tiết kỹ thuật nhỏ.
- Không tạo giao diện giả thay cho chức năng thật.
- Không báo hoàn thành khi chưa kiểm thử.
- Không báo kết nối thành công nếu chưa kết nối thực tế.
- Không tự tạo số liệu tiến độ giả.
- Không hardcode API Key.
- Không tự sử dụng dịch vụ trả phí.
- Không làm ảnh hưởng dự án khác.
- Không xóa dữ liệu ngoài phạm vi được cấp quyền.
- Không vượt qua cơ chế bảo mật của công cụ bên ngoài.
- Nghiên cứu tài liệu chính thức trước khi tích hợp.
- Ghi rõ những chức năng chưa được hỗ trợ.
- Sử dụng placeholder cho tài nguyên đồ họa khi cần, nhưng phải đánh dấu rõ.
- Ưu tiên hoàn thành sản phẩm chạy được trước khi mở rộng.

## Định nghĩa hoàn thành

Một nhiệm vụ chỉ được đánh dấu DONE khi:

- Mã nguồn đã được triển khai.
- Build thành công.
- Kiểm thử phù hợp đã chạy.
- Tiêu chí nghiệm thu đã đạt.
- Không còn lỗi nghiêm trọng đã biết.
- Tài liệu đã được cập nhật.
- Thay đổi đã được lưu trong Git.

Nếu thiếu tài nguyên, quyền truy cập hoặc môi trường kiểm thử, đánh dấu BLOCKED hoặc ghi rõ giới hạn, không giả lập kết quả thành công.

---

# XIV. NHIỆM VỤ KHỞI ĐỘNG

Bắt đầu ngay từ Giai đoạn 0.

Sau khi hoàn thành khởi tạo dự án, triển khai Giai đoạn 1 và Giai đoạn 2 trước.

Mục tiêu đầu tiên là tạo một bản EXE Desktop Pet có thể sử dụng hằng ngày với các chức năng:

- Nhân vật Chibi Tiểu Thanh Y.
- Nền trong suốt.
- Hoạt ảnh thực sự.
- Di chuyển tự động.
- Tương tác với icon.
- Tương tác với cửa sổ.
- Ngự kiếm.
- Đả tọa.
- Ngủ trên mây.
- Tính thời gian On-Screen.
- Tích lũy tu vi.
- Tăng tầng.
- Đột phá cảnh giới.
- Mở khóa trang phục.
- Mở khóa pháp bảo.
- Lưu tiến trình.

Chỉ sau khi phiên bản Desktop Pet và hệ thống tu luyện hoạt động ổn định mới chuyển sang AI Assistant, Agent Hub và MCP.

Hãy triển khai dự án thực tế, cập nhật TASKS.md liên tục và cung cấp bản chạy thử sau mỗi cột mốc quan trọng.