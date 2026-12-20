# HD V3.1 • Đo trên Windows 10 x64

Chạy cùng bộ 23 PNG HD V3, .NET 10, máy báo 4 bộ xử lý logic. Bản gốc là fabf7fa. Hai lượt mỗi trạng thái dài 6 giây, theo thứ tự Idle, Run, Magic, Run, Magic, Idle. Khởi động xong chờ 5 giây, bỏ qua 600 ms đầu mỗi trạng thái. Đo cửa sổ WPF Pet thật ở kích thước mặc định, tạm dừng di chuyển để cô lập hoạt ảnh. Dùng SQLite trong bộ nhớ. Cửa sổ không chạy tác vụ AI.

| Chỉ số | V3 | V3.1 |
|---|---:|---:|
| Run, lần đổi khung/giây | 10,32 và 10,48 | 13,97 và 13,96 |
| Magic, lần đổi khung/giây | 7,83 và 9,15 | 9,98 và 9,99 |
| Khung nhảy qua quan sát được ở Run | 44 | 0 |
| Khung nhảy qua quan sát được ở Magic | 18 | 0 |
| CPU Run, trung bình hai lượt | 1,79% | 1,40% |
| CPU Magic, trung bình hai lượt | 1,30% | 0,52% |
| CPU Idle, trung bình hai lượt | 1,10% | 1,20% |
| CPU Idle, lượt cuối | 0,32% | 0,45% |
| RAM thường trú trung bình 6 mẫu | 358,4 MiB | 125,0 MiB |
| Khoảng RAM thường trú của 6 mẫu | 336,8–373,5 MiB | 121,1–127,9 MiB |

## Cách đọc

- Đếm bước đổi chỉ số tại CompositionTarget.Rendering. Bộ đếm không thể xác định việc mất trọn chu kỳ hoặc chính xác khung nào đã lên màn hình vật lý. Khoảng cách lớn nhất giữa hai lần đổi khung ở V3.1 là 100,4 ms với Run và 122 ms với Magic. Không đảm bảo mọi lần chạy đều không giật.
- CPU tính từ chênh lệch thời gian CPU của tiến trình chia thời gian thực và số bộ xử lý logic. Ở Idle, tắt bộ quan sát frame để không ép WPF vẽ liên tục. Các trường changes, missed, observed và max trên dòng Idle của log không được đo. CPU khi nghỉ chưa cải thiện. Lượt đầu có thể chịu chi phí khởi động.
- RAM là WorkingSet64 ở cuối từng đoạn. Các mẫu không đo đỉnh khi tải lại, sử dụng DPI cao hay mở xem trước riêng. Chưa đo rò rỉ bộ nhớ dài hạn. Đo bằng dự án Perf tham chiếu mã ứng dụng, không lấy từ Task Manager của EXE đóng gói.
- Số liệu gốc ở [V3](perf-v3.txt) và [V3.1](perf-v3.1.txt). Chạy lại bằng dotnet run -c Release --project scripts/Perf trên Windows với bộ PNG ở thư mục dự án. Log results.txt nằm cạnh Perf.exe. Các chỉnh sửa sau phép đo chỉ bổ sung kiểm tra nhánh hoạt động trong --smoke, truyền trạng thái không thao tác tại nơi gọi và dọn định dạng.

## Kiểm tra hoạt ảnh

Bài thử riêng gọi trực tiếp 23 tư thế theo hai hướng ở chiều cao 200 DIP. Không ghi nhận nhảy chỉ số trong lượt này. Đã kiểm tra 95 cặp ảnh chụp renderer 180 × 210, sai số đối xứng tối đa 0,018% khi thu phóng. Ảnh ở mức giải mã thấp có thể mềm hơn bản gốc. Các file nguồn giữ nguyên SHA-256. Chuỗi chuyển động có chạy ngang 330 px, nhảy lên vị trí ngồi, rơi và tiếp đất đủ 3 frame. Đột phá hiện đủ 10 frame. Khi Windows không có thao tác hơn 3 phút, máy thử chuyển từ Working sang Sleep theo ưu tiên nghỉ. Nhánh hoạt động được kiểm tra riêng với tín hiệu giả lập.

## Kiến trúc

Bộ đếm hình dựa trên hạn khung kế tiếp, chỉ tiến một bước khi luồng giao diện bị trễ, không chạy bù dồn dập. Trên máy quá tải, chuyển động có thể chậm hơn nhịp đặt. Nhịp tu luyện vẫn tính theo thời gian đơn điệu. Bộ giải mã dùng kích thước theo DPI cho sheet ô 720 × 840, giữ nguyên tọa độ canvas và neo. Ảnh đơn, atlas và các kích thước ô khác dùng kích thước gốc. Không thay schema SQLite.
