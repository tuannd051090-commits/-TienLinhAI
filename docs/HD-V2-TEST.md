# Kiểm thử ThanhY-HD-V2 • Windows 10 x64

Đã sao lưu và đối chiếu từng tệp V1 trong dist/Backup-ThanhY-before-V2-20261220-225929.zip. Tệp trong ZIP tính từ thư mục nhân vật. Commit 7cdc9e5 chỉ đổi animations.json, sleep.png và thêm 5 sheet. SHA-256 manifest.json trước và sau đều là 926FE12AD9B5974F397B0DD9FE936EBEEBF049629633B6C29D651E9B97302F3C. Giữ nguyên EXE V1 và toàn bộ mã ứng dụng. Cả 12 PNG và JSON trong dự án và bản portable được đối chiếu với ZIP V2.

## Phép đo trên Pet

Chạy Pet WPF với SQLite trong bộ nhớ, kích thước mặc định 171 × 200 DIP. Tạm dừng di chuyển khi đo từng tư thế. Quan sát chỉ số frame tại CompositionTarget.Rendering trong khoảng ba vòng cộng 260 ms mỗi hướng, một lượt cho clip không lặp. Hai cột thời gian là trung bình khoảng cách giữa lần đổi frame quan sát được. Lệch bước là số lần nhảy qua chỉ số kế tiếp, cộng hai hướng. Không phải số đo tần số quét màn hình. Các clip hai frame có thể bỏ cả chu kỳ mà không phát hiện.

| Tư thế | Frame | FPS đặt | Phải ms | Trái ms | Lệch bước |
|---|---:|---:|---:|---:|---:|
| Idle | 4 | 5 | 312,0 | 227,7 | 3 |
| Blink | 2 | 12 | 96,7 | 110,4 | 0 |
| Walk | 6 | 10 | 128,4 | 106,3 | 4 |
| Run | 6 | 14 | 89,2 | 99,2 | 9 |
| Jump | 4 | 9 | 126,4 | 175,6 | 1 |
| Fall | 2 | 6 | 173,4 | 172,8 | 0 |
| Landing | 3 | 8 | 126,5 | 155,8 | 0 |
| Climb | 4 | 8 | 125,7 | 127,6 | 0 |
| Fly | 6 | 10 | 123,8 | 105,2 | 4 |
| Sit | 4 | 6 | 168,9 | 169,3 | 0 |
| Meditation | 4 | 5 | 205,0 | 258,6 | 2 |
| Sleep | 4 | 4 | 252,4 | 255,0 | 0 |

Bản ghi cục bộ dist/HD-V2-Checks/results.txt là nguồn số đo. Tất cả 49 khung đúng kích thước 720 × 840, neo (360,736), kiểm tra lật ở 180 × 210 cho sai số 0,000% từng khung. Ngưỡng alpha 32/255 cho lề tối thiểu 10 px, riêng Sleep tối thiểu 18 px. Mây thay đổi hình dáng, đáy dao động từ y=733 đến 748. Dù lật đúng, hình bất đối xứng có thể đổi tâm nhìn thấy khi quay đầu.

## Chuỗi chuyển động

Bật lại di chuyển, gọi bộ điều khiển thật với điểm đích thử. Run đi từ (80,560) tới (410,560) và chuyển Landing. Jump từ (410,560) lên (220,465), đạt y=408, chuyển Sit theo hành vi đậu. Fall từ đó trở về (220,560), theo sau đủ ba frame Landing 0,1,2. Đáy ba khung tiếp đất giữ y=738. Run khi thực sự chạy ngang đã đi đủ ba chu kỳ nhưng bài đo tư thế tĩnh riêng có bỏ khung. Jump trái bỏ qua khung 1 trong một lượt. Không điều chỉnh FPS hay quỹ đạo.

## Hồi quy

Release 0 lỗi, 0 cảnh báo. 19/19 xUnit đạt. Portable --smoke dùng TEMP, mã thoát 0, đọc 63 icon, đậu, bám và rời cửa sổ, xác minh ẩn/hiện, đột phá tổng hợp, phần thưởng và checkpoint. Chưa có HD riêng cho 11 trạng thái còn lại, dùng Idle theo logic có sẵn. Giữ thư mục assets cạnh EXE. Thoát bản cũ trước khi mở bản mới.

