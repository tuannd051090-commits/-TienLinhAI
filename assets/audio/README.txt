TIÊN LINH AI — BỘ ÂM THANH TIÊN HIỆP THANH THOÁT
Phiên bản 1.0

Cấu trúc
- ui/          Hiệu ứng giao diện WAV (PCM 16-bit, stereo).
- cultivation/ Hiệu ứng tu luyện WAV (PCM 16-bit, stereo).
- ambience/    Nhạc nền OGG Vorbis (stereo), đã xử lý nối vòng lặp.
- manifest.json Danh mục file, mã sự kiện, thời lượng, chế độ lặp và âm lượng gợi ý.

Gợi ý tích hợp (Electron hoặc giao diện web)
1. Giải nén và chép thư mục vào assets/audio/.
2. Ánh xạ sự kiện bằng manifest.json. Không phát toàn bộ file cùng lúc.
3. Dùng HTMLAudioElement: new Audio('assets/audio/ui/click.wav').
   Đặt volume trong khoảng 0–1; ví dụ 0.4. Gọi play() trong một tương tác người dùng.
4. Với nhạc nền bật audio.loop = true. Khi đổi cảnh, giảm dần âm lượng trước khi chuyển.
5. Hiệu ứng hover nên có giới hạn thời gian giữa hai lần phát (150–250 ms).
6. Thiết lập người dùng: bật/tắt tiếng giao diện, tiếng tu luyện, nhạc nền, và âm lượng riêng.
7. Sự kiện cultivation_loop được ánh xạ tới ambience/immortal_cave.ogg (dùng chung bản nền Động Phủ).

Các bản âm thanh được tạo riêng theo phong cách tiên hiệp thanh nhã, không sử dụng bài nhạc có sẵn.
Không tích hợp trực tiếp vào mã nguồn Tiên Linh AI vì chưa có mã nguồn trong phiên này.
