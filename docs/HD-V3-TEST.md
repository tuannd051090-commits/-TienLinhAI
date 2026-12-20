# ThanhY HD V3 • Kiểm thử trên Desktop Windows 10 x64

Trước khi tích hợp, đã lưu 21 tệp trong dist/Backup-ThanhY-HD-V2-20261220-232537.zip và kiểm tra từng tệp bằng SHA-256. ZIP lưu các tệp tương đối so với assets/characters/thanh-y. Bản portable V2 được giữ riêng.

Commit 1270ceb chỉ thêm 11 PNG và cập nhật animations.json. 12 sheet V2 trùng byte. Cả 23 sheet và JSON trong dự án và bản portable khớp tệp gốc V3. Hash manifest.json vẫn là 926FE12AD9B5974F397B0DD9FE936EBEEBF049629633B6C29D651E9B97302F3C. Không sửa mã nguồn, không đổi EXE, không mở hoặc ghi cơ sở dữ liệu chính.

## Nhịp hoạt ảnh

Cửa sổ Pet thật 171 × 200 DIP, lưu tạm trong bộ nhớ. Tạm dừng di chuyển, chọn từng trạng thái để phát theo hai hướng. Mỗi lượt quan sát khoảng ba vòng với clip lặp, một lần với clip không lặp, cộng 260 ms. Kiểm tra tên clip khớp trực tiếp, không dùng Idle dự phòng. Các tư thế được chọn chủ động trong bài thử, không khẳng định mọi trạng thái đều tự kích hoạt trong quá trình sử dụng.

Các cột phải và trái là khoảng cách trung bình giữa những lần quan sát đổi frame tại CompositionTarget.Rendering, theo ms. Lệch bước là số lần thấy chỉ số nhảy qua bước kế tiếp, cộng hai hướng. Chỉ số này có thể không phát hiện việc bỏ cả chu kỳ và không phải phép đo trực tiếp màn hình. 11 dòng đầu là hoạt ảnh mới.

| Tư thế | Khung riêng / tổng | FPS đặt | Phải ms | Trái ms | Lệch bước |
|---|---|---:|---:|---:|---:|
| Magic | 6/6 | 10 | 156,7 | 110,7 | 7 |
| Happy | 4/4 | 8 | 126,0 | 148,2 | 1 |
| Angry | 3/3 | 6 | 174,9 | 171,7 | 0 |
| Sad | 3/3 | 5 | 205,4 | 203,3 | 0 |
| Thinking | 3/3 | 5 | 207,7 | 205,7 | 0 |
| Talking | 3/3 | 8 | 138,4 | 139,2 | 2 |
| Dragged | 3/3 | 6 | 193,0 | 174,0 | 1 |
| Working | 4/4 | 7 | 143,6 | 145,4 | 0 |
| Celebration | 4/4 | 8 | 149,2 | 126,4 | 2 |
| Error | 3/3 | 6 | 210,2 | 173,2 | 2 |
| Breakthrough | 10/10 | 2 | 505,0 | 509,4 | 0 |
| Idle | 4/4 | 5 | 221,5 | 200,4 | 1 |
| Blink | 2/2 | 12 | 211,2 | 192,7 | 0 |
| Walk | 6/6 | 10 | 112,2 | 107,3 | 3 |
| Run | 6/6 | 14 | 97,4 | 95,8 | 10 |
| Jump | 4/4 | 9 | 129,1 | 124,8 | 0 |
| Fall | 2/2 | 6 | 171,5 | 177,3 | 0 |
| Landing | 3/3 | 8 | 124,2 | 138,3 | 0 |
| Fly | 6/6 | 10 | 119,0 | 113,4 | 5 |
| Sit | 4/4 | 6 | 169,0 | 203,3 | 2 |
| Climb | 4/4 | 8 | 128,2 | 124,2 | 0 |
| Meditation | 4/4 | 5 | 207,7 | 200,5 | 0 |
| Sleep | 4/4 | 4 | 252,0 | 255,2 | 0 |

## Kiểm tra hình ảnh và hồi quy

Đã kiểm tra hình ảnh của 46 khung mới. 95 khung 720 × 840 RGBA cùng neo (360,736) đều lật đối xứng với sai số 0,000% khi đo riêng tại 180 × 210. Lề nhỏ nhất 10 px ở ngưỡng alpha 32/255. Một số hình bố cục bất đối xứng vẫn có thể dịch tâm nhìn thấy khi đổi hướng. Bản ghi và PNG nằm trong dist/HD-V3-Checks.

Breakthrough hiển thị đúng thứ tự 0–9 ở hai hướng. Magic có 7 lần lệch bước trong hai lượt, nhiều nhất trong nhóm mới. Run có 10 lần lệch bước khi thử tại chỗ. Trong bài chạy ngang 330 px riêng đã quan sát đủ ba chu kỳ, nhảy theo cung đến vị trí ngồi, rơi và phát đủ ba khung tiếp đất. Chưa đo hiệu năng dài hạn.

Release 0 lỗi, 0 cảnh báo, 19/19 xUnit đạt. EXE --smoke trên bản portable dùng thư mục tạm, thoát mã 0, đọc 64 icon, đậu, bám và rời cửa sổ thử, kiểm tra ẩn/hiện, đột phá giả lập, trang bị và checkpoint SQLite.
