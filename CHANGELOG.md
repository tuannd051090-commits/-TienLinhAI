# Khởi tạo trên Windows 10 19045, Git 2.56, Codex CLI có trong PATH. Chưa thấy dotnet, MSBuild, Claude, agy, antigravity, Gemini hoặc Ollama trong PATH ban đầu.

## 2026-12-20 • Bản thử nghiệm
- Máy phát triển Windows 10 build 19045, SDK riêng .tools/dotnet 10.0.405, WindowsDesktop 10.0.16, Git 2.56. Dự án nằm tại C:\Users\tuan\OneDrive\Desktop\TienLinhAI.
- Có WPF, tray, hoạt ảnh vector, đọc Explorer, chuyển động, hồ sơ, 15 cảnh giới, phần thưởng đổi màu, SQLite và sao lưu.
- Bản thử nghiệm đầu tiên phát hiện lỗi binding khi mở hồ sơ. Đã chuyển thanh tiến trình sang OneWay.

## Bản ThanhY-02
- Tạo hình mới, tay áo và tóc chuyển động theo tư thế. Bổ sung hoa sen, tim, vệt sáng, pháp trận, sét, hiệu ứng tiếp đất và trình tự đột phá.
- Bám theo cửa sổ, tuần tra mép, rơi khi mất chỗ bám. Theo dõi icon theo tên và khoảng cách, thêm lệnh ghé con trỏ.
- Hồ sơ có ảnh đại diện, xem trang bị, làm mới lựa chọn và lịch sử khi lên cảnh giới.
- Đầu ra dist/ThanhY-02/TienLinhAI.exe. Không thay đổi schema hoặc đường dẫn dữ liệu của bản Portable trước.

## ThanhY-Assets
Tách bộ dựng hình khỏi Progress. Thêm nạp PNG, lưới, atlas, biến thể trang bị, tự tải lại, công cụ xem trước độc lập và ASSET_SPEC.md. Giữ nguyên hình cũ khi chưa có gói ngoài.

## ThanhY HD V3.1
Giữ nguyên gói HD V3 và định dạng lưu. Dùng lịch phát tuần tự, giải mã theo kích thước hiển thị, bổ sung phản ứng cục bộ. Tách thời gian hai ngày tại nửa đêm. Ghi nhận mốc tu luyện trước khi phát hiệu ứng sau khi thả nhân vật. Xem docs/HD-V3.1-PERF.md.

## Hệ thống Âm thanh Tiên Linh AI
- Tích hợp 31 âm thanh nguyên bản từ `SoundPack` và `SkillSoundPack` vào `assets/audio/` (WAV cho UI/tu luyện/chiêu thức, OGG Vorbis cho nhạc nền).
- Xây dựng `AudioManager` dùng `NAudio` + `NAudio.Vorbis` chạy hoàn toàn offline, preload hiệu ứng thường dùng, chống trùng/spam hover (180ms), giới hạn 6 kênh SFX đồng thời và crossfade nhạc nền 1.5 giây.
- Đồng bộ âm thanh tương tác UI, tu luyện, chiêu thức (bao gồm trễ 1400ms cho Tử Tiêu Thần Lôi và chọn âm thanh trong Combo Studio) và nhạc nền thông minh theo 5 tiên cảnh.
- Bổ sung tab cài đặt **Âm thanh** với thanh trượt âm lượng tổng, nhạc nền, tương tác, tu luyện, chiêu thức, nút nghe thử và lưu bền vững qua SQLite.

## Băng Tinh Trận V2.3
- Dùng họa tiết từ mẫu đã duyệt, với cột băng pha lê có thân trong suốt, cạnh sáng, hàn khí chuyển động và bụi tuyết.
- Pháp trận kết tinh theo động tác Thanh Y bản 14. Ba lượt phi băng bắt đầu tại 1,84 / 2,43 / 3,04 giây, mỗi lượt 5 tinh thể bay thẳng tăng tốc và vỡ thành mảnh băng.
- Tài nguyên 15 PNG được đóng gói cùng ứng dụng. Bộ dựng hiệu ứng hỗ trợ cả hai hướng và chế độ giảm chuyển động, bảo toàn dữ liệu tu luyện khi cập nhật.

## Băng Tinh Trận V2.4
- Ba lượt phi băng tách rõ ở 1,84 / 2,86 / 3,88 giây; tăng thời lượng lên 5,4 giây để giữ đủ chuyển động và va chạm.
- Tự chọn hướng phát lực có khoảng trống trên màn hình, bố trí lại khung xem trước và tránh cập nhật khung hình trùng.
- Tối ưu hàn khí và vệt tốc độ thành các ảnh trong suốt tái sử dụng, giúp giảm thời gian dựng hình.

## Ba lượt phát lực
- Vạn Kiếm Quy Tông thi triển ba lượt 13 kiếm, thời lượng 7,5 giây.
- Liệt Hỏa Lưu Tinh thi triển ba lượt 7 hỏa cầu, giữ đường chéo thẳng và hiệu ứng lửa V15, thời lượng 6,9 giây.
- Tử Tiêu Thần Lôi giáng ba đợt sét tách biệt, mỗi lượt có sóng xung kích, thời lượng 5,9 giây.
- Duy trì đủ ba lượt ở chế độ giảm chuyển động; đồng bộ nhịp phát lực, âm thanh, vùng xem trước và hướng thi triển.

## Hồi chiêu riêng từng tuyệt kỹ
- Mỗi tuyệt kỹ có bộ đếm hồi chiêu 20 giây độc lập từ khi thi triển. Khi kết thúc động tác, các tuyệt kỹ đã sẵn sàng có thể sử dụng ngay.
- Menu pháp thuật cập nhật số giây còn lại và tự mở lại từng chiêu khi đủ điều kiện. Tự thi triển chỉ chọn chiêu đang sẵn sàng; Combo Studio chờ đúng chiêu cần hồi và giữ thứ tự chuỗi.

## Ổn định hiệu ứng tuyệt kỹ
- Đồng hồ hoạt ảnh giới hạn bước tiến khi gặp khung hình chậm, bảo toàn các lượt phát lực và đồng bộ động tác Thanh Y, âm thanh cùng hiệu ứng.
- Cố định và thu gọn vùng vẽ riêng của từng lớp trước/sau nhân vật, giới hạn tốc độ phù hợp trên GPU dựng hình bằng phần mềm.
- Băng Tinh Trận sử dụng bộ khung bụi tuyết trong suốt tái sử dụng, giảm tải dựng hình trong khi vẫn giữ đủ ba lượt phi băng.

## Sửa số lượng hỏa cầu và độ mượt Băng Tinh Trận
- Giữ đầy đủ 7 hỏa cầu và 13 linh kiếm mỗi lượt trong chế độ thường và giảm chuyển động. Chế độ Yên tĩnh điều khiển âm thanh độc lập với hiệu ứng pháp thuật.
- Kết xuất trước hai lớp đài trận, cột băng, hàn khí, tuyết và ánh sáng quanh Thanh Y bằng mẫu đã duyệt; phi băng vẫn chuyển động liên tục theo vị trí thực.
- Duy trì lịch khung hình chính xác hơn và mục tiêu 30 fps khi thi triển trên bộ dựng hình phần mềm nếu ngân sách cho phép.

## Vạn Kiếm Quy Tông V2.5C
- Giữ chuyển động triệu hồi và pháp trận gốc. Ba lượt tấn công, mỗi lượt 13 kiếm chia thành ba luồng (39 đường bay) đánh chín điểm phân tán. Kéo dài vùng hiển thị, tái sử dụng hình học và gradient vệt kiếm.
- Release, publish, 231 kiểm thử tự động và 8/8 chiêu thực tế đạt. Vạn Kiếm đo riêng 213/219 khung cập nhật trong 7,688/7,625 giây (yên tĩnh/bình thường), có khoảng gián đoạn tối đa 219/141 ms. Đã xác minh dữ liệu tu luyện sau cập nhật.

## Tiên Linh AI v1.0.5
- Đóng gói tất cả tuyệt kỹ mới nhất, gồm Vạn Kiếm V2.5C, bằng bộ cài Windows x64 độc lập. Đầy đủ 263 tài nguyên nguồn đã được kiểm tra và giữ nguyên cơ chế sao lưu dữ liệu tu luyện trước khi cập nhật.

## Sửa độ mượt v1.0.5
- Vạn Kiếm tự điều chỉnh các điểm đánh khi không gian phía trước bị giới hạn, giữ ba luồng và chín điểm phân tán. Liên Hoa giữ đủ 24 FPS của ảnh V2.8 trong chế độ giảm chuyển động. Tái sử dụng hình học tia sáng để giảm cấp phát trong lúc thi triển.
- 233 kiểm thử tự động, 16/16 lượt thực tế ở hai chế độ và 4/4 chiêu tấn công trong thử nghiệm gián đoạn 375 ms đạt. Không có khoảng khựng trên 100 ms trong hai lượt kiểm tra thông thường. Dữ liệu tu luyện sau cập nhật đã đối chiếu.

## Đồng bộ độ mượt desktop v1.0.5
- Giới hạn nhịp dựng chiêu ở 30 FPS theo cấu hình kiểm thử đã đạt; giữ giới hạn thấp hơn ở chế độ tiết kiệm. Ở chế độ yên tĩnh, tạm dừng tiên cảnh động trong khi thi triển rồi tự khôi phục khi kết thúc. Tối ưu lớp hào quang của cả năm tiên cảnh với nhịp 30 FPS và vùng xóa cục bộ.
- Kiểm thử với Liên Hoa Linh Trì chạy trên WebView2, WPF tier 2, cấu hình tiên cảnh 60 FPS: tám chiêu đạt; khoảng khựng tối đa 78 ms so với 109 ms ban đầu, đủ số lượng ở từng lượt. 233 kiểm thử tự động đạt.

## Tiên Linh AI v1.0.6
- Phát hành các bản sửa SPELL-105-SMOOTH và DESKTOP-105-STABLE với bộ cài Windows x64 đầy đủ. 30 kiểm thử phiên bản, hiệu năng và nhịp chiêu đạt; đối chiếu toàn bộ 275 tệp giải nén, 263 tài nguyên nguồn và xác minh việc sao lưu pet.db, chặn cập nhật khi tệp dữ liệu bị khóa hoặc thư mục cài trùng vùng dữ liệu.

## Liệt Hỏa Lưu Tinh V16
- Thanh Y kết ấn và phát lực riêng ở 840, 2640, 4440 ms; đồng bộ ánh lửa tay, âm thanh và từng lượt bảy hỏa cầu. Giữ quỹ đạo V15 và thời lượng 6,9 giây. Bổ sung hỏa trận cam vàng dưới chân, xoay và cộng hưởng theo lần phát lực.
- 234/234 kiểm thử tự động; kiểm thử thực tế hai chế độ xác nhận 3/3 phát lực, 7/7/7 hỏa cầu, hỏa trận hiện diện. Cập nhật bản cài và xác minh dữ liệu tu luyện.

## Liệt Hỏa Lưu Tinh V16.1
- Thay hiệu ứng phát lực tay bằng một sóng xung kích lửa tròn, từ lòng bàn tay mở rộng và tan dần trong 600 ms ở mỗi lần phóng. Giữ nguyên pháp trận, thời điểm phát lực và 7 hỏa cầu mỗi lượt.
- 235/235 kiểm thử tự động; hai lượt kiểm thử Windows xác minh đúng ba sóng và 7/7/7 hỏa cầu. Bản cài đã cập nhật, tiến trình tu luyện đã đối chiếu.

## Liệt Hỏa Lưu Tinh V16.2
- Kết ấn một lần ở đầu chiêu, sau đó luân phiên tư thế mở tay và phát lực ba lần. Duy trì lửa quanh Thanh Y giữa các lượt, giữ nguyên sóng xung kích, pháp trận và số lượng hỏa cầu.
- 237 kiểm thử tự động đạt; hai lượt thực tế xác minh đúng ba lần đưa tay, không lặp kết ấn và 7/7/7 hỏa cầu. Dữ liệu tu luyện sau cập nhật đã đối chiếu.

## Tiên Linh AI v1.0.7
- Phát hành Liệt Hỏa Lưu Tinh V16.2 đã duyệt: kết ấn một lần, ba lần phát lực tay, sóng xung kích lửa tròn và hỏa trận dưới chân. Đủ tài nguyên và kế thừa tối ưu v1.0.6.
- 35/35 kiểm thử phát hành đạt, đối chiếu 265 tài nguyên đã theo dõi và toàn bộ 277 tệp trong bộ cài. Bản sao pet.db và backup giữ nguyên sau khi giải nén; kiểm thử chặn dữ liệu bị khóa đạt.
