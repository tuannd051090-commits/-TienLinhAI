# ThanhY-HD-V1 • Kiểm tra trên Windows 10

Đã sao lưu toàn bộ thư mục nhân vật tại dist/Backup-ThanhY-20261220-201930.zip trước khi nhập. ZIP chứa các tệp tương đối so với assets/characters/thanh-y. Hash SHA-256 của manifest.json trước và sau đều là 926FE12AD9B5974F397B0DD9FE936EBEEBF049629633B6C29D651E9B97302F3C. Tất cả 7 sheet và animations.json trùng byte với ZIP gốc ở cả dự án và bản portable. Không thay đổi mã nguồn, EXE hay thông tin trang bị.

## Phép đo

Cửa sổ Pet WPF thật, SQLite trong bộ nhớ, tạm dừng tự di chuyển để phát từng trạng thái ở vị trí cố định. Cửa sổ mặc định 171 × 200 DIP. Đo chỉ số khung tại sự kiện CompositionTarget.Rendering, mỗi hướng khoảng 3 vòng cộng 260 ms, Blink phát một lần. Đây là số đo tại ứng dụng, không đo trực tiếp tần số quét màn hình. Hai cột thời gian là khoảng cách trung bình giữa hai lần quan sát đổi frame, tính bằng ms. Lệch bước là số lần quan sát nhảy qua chỉ số kế tiếp trong lượt cuối, cộng hai hướng.

| Trạng thái | Frame | FPS đặt | Phải ms | Trái ms | Lệch bước | Cao ảnh hữu hình ở cửa sổ 200 DIP |
|---|---:|---:|---:|---:|---:|---:|
| Idle | 4 | 5 | 235,5 | 199,9 | 2 | 160–161 |
| Blink | 2 | 12 | 115,5 | 131,7 | 0 | 160 |
| Walk | 6 | 10 | 101,7 | 105,8 | 1 | 158–159 |
| Fly | 6 | 10 | 102,7 | 100,5 | 0 | 116–124 |
| Sit | 4 | 6 | 170,6 | 168,2 | 0 | 122 |
| Meditation | 4 | 5 | 219,4 | 199,6 | 1 | 134–135 |
| Sleep | 4 | 4 | 270,9 | 256,9 | 1 | 123–129 |

Không đảm bảo mượt tuyệt đối. Lượt đầu Walk và Fly bỏ khung nhiều hơn khi có tác vụ đồng thời. Blink chỉ có hai frame, không thể suy rộng độ ổn định từ một lần chuyển. Bản ghi cục bộ trong dist/HD-V1-Checks/results.txt và first.txt. Lượt đầu có thể chứa chỉ số cũ khi đổi tư thế, lượt cuối khởi tạo frame 0 trước khi lấy mẫu.

## Hình học

30 frame RGBA 720 × 840 đều dùng neo (360,736). Ở ngưỡng alpha 32/255, mọi frame đều có lề tối thiểu 10 px. Đáy ảnh ở y=737–738 trừ Fly có kiếm và tua rủ tới y=796–797. Tâm hộp bao hình Idle lệch trái 75,5–85 px và Walk lệch 87–103,5 px. Khi lật, hộp bao có thể dịch khoảng 36–40 DIP cho Idle, 41–49 DIP cho Walk ở chiều cao 200 DIP. Đây là độ lệch của vùng ảnh kể cả tóc và lụa, không phải thay đổi tọa độ cửa sổ. So sánh ảnh chụp riêng renderer 180 × 210 với bản đảo chiều cho sai số 0,000% ở cả 30 khung.

## Hồi quy và sử dụng

Build Release không lỗi/cảnh báo, 19/19 xUnit đạt. EXE dist/ThanhY-HD-V1/TienLinhAI.exe --smoke thoát 0, đọc 62 icon, đậu icon, bám và rời cửa sổ, kiểm tra ẩn hiện, mốc cảnh giới giả lập và SQLite. Mở Preview.cmd để chọn riêng Blink hoặc các tư thế khác. Giữ toàn bộ thư mục assets cạnh EXE khi sao chép. 16 trạng thái chưa có ảnh ngoài dùng Idle theo logic hiện tại. Để trở về hình tích hợp, đổi tên animations.json thành animations.disabled.json ở thư mục tài nguyên đang dùng. Không cần thay cơ sở dữ liệu.
