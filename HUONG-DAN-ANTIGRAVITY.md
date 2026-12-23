# Tiểu Thanh Y — Action Concept V1
## Tài nguyên
5 bảng PNG RGBA, 26 tư thế, dựa trên ThanhY-HD-V3. **Đây là concept pose sheet, chưa phải sprite sheet đã căn khớp runtime.** Giữ nguyên ảnh nguồn; không ghi đè sprite HD V3, VFX V2 và Tuyệt Kỹ V1.1. Không tự vẽ lại nhân vật.

| Sheet | Lưới đọc trái sang phải, trên xuống dưới | Nội dung |
|---|---|---|
| run-bell.png | 3 x 2 | 6 tư thế chạy lắc chuông, biểu cảm vui, nhắm mắt, quyết tâm; chuông đổi góc |
| read-calendar.png | 2 x 2 | 4 tư thế: mở lịch, đọc, chỉ sự kiện, thông báo |
| write-notes.png | 2 x 2 | 4 tư thế: suy nghĩ, viết, chớp mắt khi viết, hoàn thành |
| cast-hand-seal.png | 3 x 2 | 6 tư thế: chuẩn bị, chắp tay, kết ấn, tụ khí, mở tay, thi triển |
| summon-sword.png | 3 x 2 | 6 tư thế: kết ấn, nâng tay, kiếm hiện, dẫn kiếm, phóng, thu trận |

## Nhiệm vụ cho Antigravity
1. Đọc kiến trúc renderer WPF/.NET thực tế, animations.json, state machine, VFX và spell engine đang dùng. Tạo nhánh phát triển, không sửa logic tu vi và dữ liệu hiện có.
2. Đọc ảnh RGBA gốc, loại bỏ viền/nhiễu alpha còn sót nếu cần. Kiểm tra từng sprite trước khi cắt, không cắt mù theo lưới nếu phụ kiện lấn sang ô khác. Trong mỗi nhóm, căn tỷ lệ đầu và thân, điểm chân và anchor giống chính xác HD V3. Chuẩn hóa thành canvas 720×840, anchor [360,736], facing right nếu app vẫn dùng thông số này. Không kéo méo, không phóng to vượt chất lượng ảnh nguồn. Dùng hình ảnh thật trong gói, không dựng nhân vật bằng hình vector hoặc tái tạo lại mặt.
3. Kiểm tra trên nền sáng/tối, tỷ lệ hiển thị nhỏ. Bổ sung đăng ký 5 animation mới; giữ 23 trạng thái cũ. Cache hợp lý; không mặc nhiên nạp mọi atlas HD cùng lúc.
4. RunBell: chu kỳ 6 frame, bắt đầu thử 8–10 fps rồi tinh chỉnh dựa trên preview; duy trì tốc độ chạy và chuyển hướng bằng motion controller; lắc chuông đúng nhịp, âm thanh nếu người dùng bật, không phát liên tục. Báo thức đến giờ -> chạy một đoạn ngắn, lắc chuông, hiện bubble, trở về idle. Có tùy chọn tắt chạy/âm thanh.
5. ReadCalendar: mở lịch -> đọc -> chỉ vào lịch -> thông báo, giữ frame đọc khi chưa đổi dữ liệu; bubble lấy thông tin lịch thật, không lấy chữ từ hình. Không che bảng Linh Lịch hoặc cướp focus.
6. WriteNotes: suy nghĩ -> viết -> kết thúc; chỉ chạy khi panel Ghi chú hoạt động hoặc có yêu cầu, lặp nhẹ hai tư thế viết; khi lưu thành công thì vui vẻ, lỗi thì dùng trạng thái Error. Không sửa nội dung ghi chú ngoài thao tác người dùng.
7. CastHandSeal: đồng bộ từ 0 đến 2 giây (tham số được chỉnh); từng pha có nét mặt và tay khác nhau, tránh chỉ di chuyển toàn ảnh. Đặt linh khí/ấn phù ở layer VFX sau/trước sprite.
8. SummonSword: trình tự 6 key pose; mở đầu kết ấn, triệu hồi, dẫn kiếm, phóng kiếm, kết thúc. Một số frame nguồn có linh kiếm đã gộp; tránh render thêm kiếm trùng lên kiếm trong sprite. Nếu cần nhiều kiếm, dùng asset immortal-sword.png và engine Vạn Kiếm Quy Tông riêng; chuẩn bị sprite tay/nhân vật tách kiếm trước, không để kiếm bake đứng yên trong pha phóng. Tách chuyển động nhân vật và hiệu ứng quỹ đạo.
9. Combo Studio: đăng ký các action ID RunBell, ReadCalendar, WriteNotes, CastHandSeal, SummonSword để người dùng nối với VFX độc lập, điều chỉnh thời lượng và phạm vi của hiệu ứng; dùng clock monotonic, không phụ thuộc FPS.
10. Mỗi hành động có transition enter/loop/exit, ngắt khi bị kéo thả, ẩn hoặc tạm dừng toàn màn hình; không chặn icon/chuột. Ưu tiên thông báo cần thiết trước combo tự động. Kiểm thử 100% và 150% DPI, màn hình sáng/tối, chạy qua lại, trạng thái chuyển cảnh, không bị nhảy vị trí đầu/chân, không tăng RAM theo số lần phát.
## Kiểm thử
- Build ứng dụng, kiểm tra 5 hành động mới trong menu preview; quay GIF/video từ EXE thật; so sánh ID và sprite cũ.
- Đảm bảo không ảnh hưởng lưu lịch, ghi chú, cảnh giới hoặc trạng thái cũ.
- Tài nguyên đã kiểm tra có kênh RGBA, chưa cắt frame/căn anchor; một số ảnh có nhiễu viền alpha nhẹ, cần kiểm tra khi tách. Chưa chạy và kiểm thử Windows.
